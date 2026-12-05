using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FarmLife.Core.Network
{
    /// <summary>
    /// Native STOMP 1.2 WebSocket client connecting to realtime-service (/ws-farmlife) through API Gateway.
    /// </summary>
    public class StompClient : MonoBehaviour
    {
        public static StompClient Instance { get; private set; }

        [Header("WebSocket Config")]
        [SerializeField] private string wsUrl = ApiEndpoints.DefaultWsUrl;

        private ClientWebSocket webSocket;
        private CancellationTokenSource cts;
        private int subscriptionCounter = 0;
        private bool isConnected = false;

        private readonly Dictionary<string, List<Action<string>>> topicHandlers = new();
        private readonly ConcurrentQueue<(string destination, string body)> incomingQueue = new();
        private readonly ConcurrentQueue<string> logQueue = new();

        public bool IsConnected => isConnected;
        public event Action OnStompConnected;
        public event Action OnStompDisconnected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static StompClient EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("StompClient");
            return go.AddComponent<StompClient>();
        }

        private void Update()
        {
            while (logQueue.TryDequeue(out string msg))
            {
                Debug.Log(msg);
            }

            while (incomingQueue.TryDequeue(out var msg))
            {
                if (topicHandlers.TryGetValue(msg.destination, out var handlers))
                {
                    for (int i = 0; i < handlers.Count; i++)
                    {
                        try
                        {
                            handlers[i]?.Invoke(msg.body);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"[StompClient] Handler error on {msg.destination}: {ex}");
                        }
                    }
                }
            }
        }

        public async void Connect()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode) return;
            if (webSocket != null && webSocket.State == WebSocketState.Open) return;

            Disconnect();

            cts = new CancellationTokenSource();
            webSocket = new ClientWebSocket();
            string token = AuthManager.AccessToken;
            string connectUri = $"{wsUrl}?token={Uri.EscapeDataString(token)}";

            try
            {
                webSocket.Options.SetRequestHeader("Authorization", $"Bearer {token}");
                await webSocket.ConnectAsync(new Uri(connectUri), cts.Token);

                string connectFrame =
                    "CONNECT\n" +
                    "accept-version:1.2,1.1,1.0\n" +
                    "heart-beat:10000,10000\n" +
                    $"Authorization:Bearer {token}\n" +
                    $"X-Player-Id:{AuthManager.PlayerId}\n\n\0";

                await SendRawAsync(connectFrame);
                _ = ReceiveLoopAsync(cts.Token);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StompClient] WebSocket connect failed (will run REST-only): {ex.Message}");
                isConnected = false;
            }
        }

        public void Subscribe(string destination, Action<string> onMessage)
        {
            if (string.IsNullOrEmpty(destination) || onMessage == null) return;

            bool isNewTopic = !topicHandlers.ContainsKey(destination);
            if (isNewTopic)
            {
                topicHandlers[destination] = new List<Action<string>>();
            }
            if (!topicHandlers[destination].Contains(onMessage))
            {
                topicHandlers[destination].Add(onMessage);
            }

            if (isConnected && isNewTopic)
            {
                _ = SendSubscribeFrameAsync(destination);
            }
        }

        public void Unsubscribe(string destination, Action<string> onMessage)
        {
            if (topicHandlers.TryGetValue(destination, out var handlers))
            {
                handlers.Remove(onMessage);
            }
        }

        private async Task SendSubscribeFrameAsync(string destination)
        {
            string subId = $"sub-{Interlocked.Increment(ref subscriptionCounter)}";
            string frame = $"SUBSCRIBE\nid:{subId}\ndestination:{destination}\n\n\0";
            await SendRawAsync(frame);
        }

        private async Task SendRawAsync(string text)
        {
            if (webSocket == null || webSocket.State != WebSocketState.Open) return;
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token);
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            var buffer = new byte[8192];
            var sb = new StringBuilder();

            try
            {
                while (!token.IsCancellationRequested && webSocket != null && webSocket.State == WebSocketState.Open)
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }

                    string chunk = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    sb.Append(chunk);

                    if (result.EndOfMessage)
                    {
                        string fullPayload = sb.ToString();
                        sb.Clear();
                        ProcessStompFrames(fullPayload);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                logQueue.Enqueue($"[StompClient] Receive loop ended: {ex.Message}");
            }
            finally
            {
                isConnected = false;
                OnStompDisconnected?.Invoke();
            }
        }

        private void ProcessStompFrames(string raw)
        {
            string[] frames = raw.Split('\0');
            for (int i = 0; i < frames.Length; i++)
            {
                string frame = frames[i].TrimStart('\r', '\n');
                if (string.IsNullOrWhiteSpace(frame)) continue;

                int headerEnd = frame.IndexOf("\n\n", StringComparison.Ordinal);
                string headerBlock = headerEnd >= 0 ? frame.Substring(0, headerEnd) : frame;
                string body = headerEnd >= 0 ? frame.Substring(headerEnd + 2) : string.Empty;

                string[] headerLines = headerBlock.Split('\n');
                string command = headerLines[0].Trim();

                if (command == "CONNECTED")
                {
                    isConnected = true;
                    logQueue.Enqueue("[StompClient] STOMP CONNECTED to FarmLife Realtime.");
                    foreach (var dest in topicHandlers.Keys)
                    {
                        _ = SendSubscribeFrameAsync(dest);
                    }
                    OnStompConnected?.Invoke();
                }
                else if (command == "MESSAGE")
                {
                    string destination = null;
                    for (int h = 1; h < headerLines.Length; h++)
                    {
                        string line = headerLines[h];
                        if (line.StartsWith("destination:", StringComparison.OrdinalIgnoreCase))
                        {
                            destination = line.Substring("destination:".Length).Trim();
                            break;
                        }
                    }

                    if (!string.IsNullOrEmpty(destination))
                    {
                        incomingQueue.Enqueue((destination, body));
                    }
                }
            }
        }

        public void ClearSubscriptions()
        {
            topicHandlers.Clear();
        }

        public void Disconnect()
        {
            isConnected = false;
            try
            {
                cts?.Cancel();
                if (webSocket != null && webSocket.State == WebSocketState.Open)
                {
                    _ = webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
                }
                webSocket?.Dispose();
            }
            catch
            {
            }
            webSocket = null;
            cts = null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Disconnect();
            }
        }
    }
}
