using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class Sc_TabletInputReceiver : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform pointsParent;
    [SerializeField] private Sc_RippleManager rippleManager;

    [Header("Input")]
    [SerializeField] private int port = 8080;

    private HttpListener listener;
    private readonly ConcurrentQueue<TapData> tapQueue = new();

    [Serializable]
    private class TapData
    {
        public float x;
        public float y;
        public float duration;
    }

    private void Start()
    {
        listener = new HttpListener();
        listener.Prefixes.Add($"http://*:{port}/");
        listener.Start();

        Debug.Log($"Tablet input ready. Port: {port}");
        _ = ListenLoop();
    }

    private async Task ListenLoop()
    {
        while (listener != null && listener.IsListening)
        {
            try
            {
                var context = await listener.GetContextAsync();
                _ = HandleRequest(context);
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
        }
    }

    private async Task HandleRequest(HttpListenerContext context)
    {
        string path = context.Request.Url.AbsolutePath;

        if (context.Request.HttpMethod == "GET" && path == "/")
        {
            byte[] html = Encoding.UTF8.GetBytes(GetHtml());
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = html.Length;
            await context.Response.OutputStream.WriteAsync(html, 0, html.Length);
            context.Response.Close();
            return;
        }

        if (context.Request.HttpMethod == "POST" && path == "/tap")
        {
            using var reader = new StreamReader(context.Request.InputStream);
            string json = await reader.ReadToEndAsync();
            TapData data = JsonUtility.FromJson<TapData>(json);

            if (data != null)
                tapQueue.Enqueue(data);

            byte[] response = Encoding.UTF8.GetBytes("OK");
            context.Response.ContentType = "text/plain";
            context.Response.ContentLength64 = response.Length;
            await context.Response.OutputStream.WriteAsync(
                response, 0, response.Length);
            context.Response.Close();
            return;
        }

        context.Response.StatusCode = 404;
        context.Response.Close();
    }

    private void Update()
    {
        while (tapQueue.TryDequeue(out TapData tap))
        {
            TriggerRipple(tap);
        }
    }

    private void TriggerRipple(TapData tap)
    {
        Sc_Point[] points =
            pointsParent.GetComponentsInChildren<Sc_Point>();

        if (points.Length == 0)
            return;

        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minZ = float.PositiveInfinity;
        float maxZ = float.NegativeInfinity;

        foreach (Sc_Point point in points)
        {
            Vector3 p = point.transform.position;
            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minZ = Mathf.Min(minZ, p.z);
            maxZ = Mathf.Max(maxZ, p.z);
        }

        // iPad左→UnityのminX、右→maxX
        float targetX = Mathf.Lerp(minX, maxX, Mathf.Clamp01(tap.x));

        // iPad上→UnityのmaxZ、下→minZ
        float targetZ = Mathf.Lerp(maxZ, minZ, Mathf.Clamp01(tap.y));

        Sc_Point nearest = null;
        float bestDistance = float.PositiveInfinity;

        foreach (Sc_Point point in points)
        {
            Vector3 p = point.transform.position;
            float distance = (p.x - targetX) * (p.x - targetX)
                           + (p.z - targetZ) * (p.z - targetZ);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = point;
            }
        }


        if (nearest != null)
        {
            // 接触時間の設定（秒）
            const float minDuration = 0.08f;
            const float maxDuration = 0.80f;

            // 短い接触ほど強く、長い接触ほど弱くする
            float t = Mathf.InverseLerp(
                minDuration,
                maxDuration,
                tap.duration
            );

            // Strengthを0.2～1.0に制限
            float strength = Mathf.Lerp(1.0f, 0.2f, t);

            rippleManager.StartRipple(nearest, strength);

            Debug.Log(
                $"Tablet tap -> {nearest.name}, " +
                $"Duration: {tap.duration:F3}s, " +
                $"Strength: {strength:F2}"
            );
        }

    }

    private string GetHtml()
    {
        return @"<!DOCTYPE html>
<html lang='ja'>
<head>
<meta name='viewport' content='width=device-width, initial-scale=1,
maximum-scale=1, user-scalable=no'>
<meta charset='utf-8'>
<title>WalkScape Input</title>
<style>
html,body {
  margin:0; width:100%; height:100%; overflow:hidden;
  touch-action:none; font-family:sans-serif;
  background:#d9f3f0; color:#174b50;
}
#pad {
  width:100%; height:100%; display:flex;
  align-items:center; justify-content:center;
  flex-direction:column; touch-action:none;
}
h1 { font-size:2rem; margin:0 0 12px; }
p { font-size:1.1rem; text-align:center; padding:0 20px; }
#status { position:absolute; bottom:20px; font-size:1rem; }
</style>
</head>
<body>
<div id='pad'>
  <h1>WalkScape</h1>
  <p>画面の好きな場所をタップして<br>波紋を発生させよう</p>
  <div id='status'>入力待機中</div>
</div>
<script>
const statusText = document.getElementById(""status"");

let activePointer = null;
let startTime = 0;
let startX = 0;
let startY = 0;
let sent = false;
let longPressTimer = null;

const LONG_PRESS_MS = 1000;

function getPosition(event) {
    const rect = event.currentTarget.getBoundingClientRect();

    return {
        x: Math.max(0, Math.min(1, (event.clientX - rect.left) / rect.width)),
        y: Math.max(0, Math.min(1, (event.clientY - rect.top) / rect.height))
    };
}

async function sendTap() {
    if (sent || activePointer === null) return;

    sent = true;

    const duration = (Date.now() - startTime) / 1000;

    clearTimeout(longPressTimer);

    statusText.textContent = ""送信中..."";

    try {
        const response = await fetch(""/tap"", {
            method: ""POST"",
            headers: {
                ""Content-Type"": ""application/json""
            },
            body: JSON.stringify({
                x: startX,
                y: startY,
                duration: duration
            })
        });

        if (!response.ok) {
            throw new Error(""送信失敗"");
        }

        statusText.textContent =
            `送信完了！ ${duration.toFixed(2)}秒`;
    } catch (error) {
        statusText.textContent = ""送信に失敗しました"";
        console.error(error);
    }
}

const touchArea = document.getElementById(""pad"");

touchArea.addEventListener(""pointerdown"", (event) => {
    if (activePointer !== null) return;

    event.preventDefault();

    activePointer = event.pointerId;
    sent = false;
    startTime = Date.now();

    const pos = getPosition(event);
    startX = pos.x;
    startY = pos.y;

    touchArea.setPointerCapture(event.pointerId);
    statusText.textContent = ""タッチ中..."";

    longPressTimer = setTimeout(() => {
        sendTap();
    }, LONG_PRESS_MS);
});

function finishTouch(event) {
    if (event.pointerId !== activePointer) return;

    clearTimeout(longPressTimer);

    if (!sent) {
        sendTap();
    }

    activePointer = null;
}

touchArea.addEventListener(""pointerup"", finishTouch);
touchArea.addEventListener(""pointercancel"", finishTouch);
</script>
</body>
</html>";
    }

    private void OnDestroy()
    {
        if (listener != null)
        {
            listener.Stop();
            listener.Close();
            listener = null;
        }
    }
}
