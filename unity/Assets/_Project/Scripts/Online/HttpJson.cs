using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace FishingPOV.Online
{
    /// <summary>Gọi HTTP trả về JSON, dùng UnityWebRequest (không cần cài SDK Firebase).</summary>
    public static class HttpJson
    {
        public class Result
        {
            public bool ok;
            public long status;
            public string text;
            public string error;
        }

        public static IEnumerator PostJson(string url, string json, string bearer, int timeout, Action<Result> done)
        {
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json ?? "{}"));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(bearer)) req.SetRequestHeader("Authorization", "Bearer " + bearer);
                req.timeout = timeout;
                yield return req.SendWebRequest();
                done(Wrap(req));
            }
        }

        public static IEnumerator PostForm(string url, WWWForm form, int timeout, Action<Result> done)
        {
            using (var req = UnityWebRequest.Post(url, form))
            {
                req.timeout = timeout;
                yield return req.SendWebRequest();
                done(Wrap(req));
            }
        }

        public static IEnumerator Get(string url, string bearer, int timeout, Action<Result> done)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                if (!string.IsNullOrEmpty(bearer)) req.SetRequestHeader("Authorization", "Bearer " + bearer);
                req.timeout = timeout;
                yield return req.SendWebRequest();
                done(Wrap(req));
            }
        }

        private static Result Wrap(UnityWebRequest req)
        {
            return new Result
            {
                ok = req.result == UnityWebRequest.Result.Success,
                status = req.responseCode,
                text = req.downloadHandler != null ? req.downloadHandler.text : null,
                error = req.error
            };
        }
    }
}
