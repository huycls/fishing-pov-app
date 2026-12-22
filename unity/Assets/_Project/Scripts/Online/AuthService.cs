using System;
using System.Collections;
using FishingPOV.Save;
using UnityEngine;

namespace FishingPOV.Online
{
    /// <summary>
    /// Đăng nhập ẩn danh Firebase qua REST API (không cần SDK):
    /// - Lần đầu online: accounts:signUp -> nhận uid + refreshToken (lưu vào save).
    /// - Các lần sau: dùng refreshToken đổi lấy idToken (hết hạn sau ~1 giờ).
    /// idToken được gửi kèm mọi request, server xác minh bằng Firebase Admin SDK.
    ///
    /// TODO: liên kết tài khoản Google Play Games / Game Center để giữ dữ liệu khi đổi máy.
    /// TODO: gửi kèm token Play Integrity (Android) / App Attest (iOS).
    /// </summary>
    public class AuthService
    {
        [Serializable] private class SignUpResp { public string idToken; public string refreshToken; public string expiresIn; public string localId; }
        [Serializable] private class RefreshResp { public string id_token; public string refresh_token; public string expires_in; public string user_id; }

        private readonly BackendConfig _cfg;
        private readonly PlayerProfile _p;
        private string _idToken;
        private DateTime _expiresAt;

        public bool IsSignedIn => !string.IsNullOrEmpty(_p.playerId);
        public string PlayerId => _p.playerId;

        public AuthService(BackendConfig cfg, PlayerProfile profile)
        {
            _cfg = cfg;
            _p = profile;
        }

        /// <summary>Lấy idToken hợp lệ (tự đăng ký / làm mới nếu cần). Callback nhận null nếu thất bại.</summary>
        public IEnumerator GetIdToken(Action<string> done)
        {
            if (!string.IsNullOrEmpty(_idToken) && DateTime.UtcNow < _expiresAt)
            {
                done(_idToken);
                yield break;
            }

            if (string.IsNullOrEmpty(_p.refreshToken))
                yield return SignUpAnonymous();
            else
                yield return Refresh();

            done(_idToken);
        }

        private IEnumerator SignUpAnonymous()
        {
            var url = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + _cfg.firebaseApiKey;
            HttpJson.Result res = null;
            yield return HttpJson.PostJson(url, "{\"returnSecureToken\":true}", null, _cfg.requestTimeoutSeconds, r => res = r);
            if (!res.ok) { Debug.LogWarning($"[Auth] signUp lỗi {res.status}: {res.error} {res.text}"); yield break; }

            var d = JsonUtility.FromJson<SignUpResp>(res.text);
            _p.playerId = d.localId;
            _p.refreshToken = d.refreshToken;
            SetToken(d.idToken, d.expiresIn);
            Core.GameServices.SaveNow();
            Debug.Log($"[Auth] Đã tạo tài khoản ẩn danh {_p.playerId}");
        }

        private IEnumerator Refresh()
        {
            var url = "https://securetoken.googleapis.com/v1/token?key=" + _cfg.firebaseApiKey;
            var form = new WWWForm();
            form.AddField("grant_type", "refresh_token");
            form.AddField("refresh_token", _p.refreshToken);
            HttpJson.Result res = null;
            yield return HttpJson.PostForm(url, form, _cfg.requestTimeoutSeconds, r => res = r);
            if (!res.ok)
            {
                Debug.LogWarning($"[Auth] refresh lỗi {res.status}: {res.error} {res.text}");
                // refreshToken bị thu hồi -> cần đăng ký lại (mất liên kết với bảng xếp hạng cũ)
                if (res.status == 400) { _p.refreshToken = null; _p.playerId = null; }
                yield break;
            }
            var d = JsonUtility.FromJson<RefreshResp>(res.text);
            _p.playerId = d.user_id;
            _p.refreshToken = d.refresh_token;
            SetToken(d.id_token, d.expires_in);
        }

        private void SetToken(string token, string expiresIn)
        {
            _idToken = token;
            int.TryParse(expiresIn, out var secs);
            _expiresAt = DateTime.UtcNow.AddSeconds(Mathf.Max(60, secs - 120));
        }
    }
}
