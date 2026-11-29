// Clau Pet 브리지 (Unity 에디터 전용, 읽기 전용)
// 이 스크립트는 Clau Pet 이 Unity 씬의 오브젝트·컴포넌트·플레이 상태·콘솔 로그를 "보기만" 할 수 있게 해 줍니다.
//  - 내 컴퓨터 안(127.0.0.1)에서만 열리고, Library/ClauBridge/bridge.json 에 적힌 토큰이 있어야 응답합니다.
//  - 씬이나 에셋을 바꾸는 기능은 없습니다. 빌드에는 포함되지 않습니다 (Editor 폴더).
//  - 지우려면 Clau Pet 런처 → Unity 탭 → "브리지 제거"를 누르거나 Assets/Editor/ClauBridge 폴더를 지우세요.
#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClauPet
{
    [InitializeOnLoad]
    public static class ClauBridge
    {
        const string Version = "1";
        const int PortFrom = 47910, PortTo = 47960;
        const int MaxNodes = 3000, MaxLogs = 300, MaxProps = 80;

        static HttpListener listener;
        static readonly ConcurrentQueue<HttpListenerContext> queue = new ConcurrentQueue<HttpListenerContext>();
        static string token;
        static int port;
        static readonly object logLock = new object();
        static readonly List<LogEntry> logs = new List<LogEntry>();
        static int logCounter;
        static int selectionVersion;
        static readonly List<Component> revisionComponents = new List<Component>();

        struct LogEntry { public int i; public string type, msg, stack; public double time; }

        static ClauBridge()
        {
            try { Start(); } catch (Exception e) { Debug.LogWarning("[ClauBridge] 시작 실패: " + e.Message); }
        }

        static string BridgeFile => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "ClauBridge", "bridge.json");

        static void Start()
        {
            token = SessionState.GetString("ClauBridge.token", "");
            if (string.IsNullOrEmpty(token)) { token = Guid.NewGuid().ToString("N"); SessionState.SetString("ClauBridge.token", token); }
            int last = SessionState.GetInt("ClauBridge.port", 0);
            var ports = new List<int>();
            if (last > 0) ports.Add(last);
            for (int p = PortFrom; p <= PortTo; p++) if (p != last) ports.Add(p);
            foreach (int p in ports)
            {
                var l = new HttpListener();
                l.Prefixes.Add("http://127.0.0.1:" + p + "/");
                try { l.Start(); listener = l; port = p; break; }
                catch { try { l.Close(); } catch { } }
            }
            if (listener == null) { Debug.LogWarning("[ClauBridge] 빈 포트를 찾지 못했어요"); return; }
            SessionState.SetInt("ClauBridge.port", port);
            listener.BeginGetContext(OnContext, listener);

            Directory.CreateDirectory(Path.GetDirectoryName(BridgeFile));
            File.WriteAllText(BridgeFile, "{\"port\":" + port + ",\"token\":\"" + token + "\",\"pid\":" + System.Diagnostics.Process.GetCurrentProcess().Id + ",\"version\":\"" + Version + "\",\"unity\":\"" + Esc(Application.unityVersion) + "\"}");

            EditorApplication.update += Pump;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Quit;
            Application.logMessageReceivedThreaded += OnLog;
            Selection.selectionChanged += () => selectionVersion++;
        }

        static void Stop()
        {
            EditorApplication.update -= Pump;
            Application.logMessageReceivedThreaded -= OnLog;
            try { listener?.Stop(); listener?.Close(); } catch { }
            listener = null;
        }
        static void Quit() { Stop(); try { File.Delete(BridgeFile); } catch { } }

        static void OnContext(IAsyncResult ar)
        {
            var l = (HttpListener)ar.AsyncState;
            HttpListenerContext ctx = null;
            try { ctx = l.EndGetContext(ar); } catch { return; }
            try { l.BeginGetContext(OnContext, l); } catch { }
            if (ctx != null) queue.Enqueue(ctx);
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            lock (logLock)
            {
                var lines = (stack ?? "").Split('\n');
                logs.Add(new LogEntry { i = ++logCounter, type = type.ToString(), msg = Cut(msg, 1500), stack = Cut(string.Join("\n", lines, 0, Math.Min(8, lines.Length)), 1500), time = DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds });
                if (logs.Count > MaxLogs) logs.RemoveAt(0);
            }
        }

        // 요청은 메인 스레드에서 처리 (Unity API 는 메인 스레드에서만)
        static void Pump()
        {
            int n = 0;
            while (n++ < 20 && queue.TryDequeue(out var ctx))
            {
                string body; int code = 200;
                try
                {
                    var req = ctx.Request;
                    if (req.Headers["X-Clau-Token"] != token || req.HttpMethod != "GET") { code = 403; body = "{\"ok\":false,\"error\":\"forbidden\"}"; }
                    else body = Route(req.Url.AbsolutePath, req.QueryString);
                    if (body == null) { code = 404; body = "{\"ok\":false,\"error\":\"not found\"}"; }
                }
                catch (Exception e) { code = 500; body = "{\"ok\":false,\"error\":\"" + Esc(e.Message) + "\"}"; }
                try
                {
                    var bytes = Encoding.UTF8.GetBytes(body);
                    ctx.Response.StatusCode = code;
                    ctx.Response.ContentType = "application/json; charset=utf-8";
                    ctx.Response.ContentLength64 = bytes.Length;
                    ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                    ctx.Response.OutputStream.Close();
                }
                catch { }
            }
        }

        static string Route(string path, System.Collections.Specialized.NameValueCollection q)
        {
            switch (path)
            {
                case "/status": return Status();
                case "/hierarchy": return Hierarchy(Int(q["depth"], 4));
                case "/object": { var go = Find(q["id"]); return go ? ObjectJson(go) : "{\"ok\":false,\"error\":\"오브젝트를 찾지 못했어요\"}"; }
                case "/selection": { var go = Selection.activeGameObject; return go ? ObjectJson(go) : "{\"ok\":true,\"none\":true}"; }
                case "/find": return FindByName(q["q"] ?? "");
                case "/logs": return Logs(Int(q["since"], 0));
            }
            return null;
        }

        // ---------- 상태 ----------
        static string Status()
        {
            var sb = new StringBuilder("{\"ok\":true");
            sb.Append(",\"project\":\"").Append(Esc(Path.GetFileName(Directory.GetParent(Application.dataPath).FullName))).Append('"');
            sb.Append(",\"unity\":\"").Append(Esc(Application.unityVersion)).Append('"');
            sb.Append(",\"playing\":").Append(B(EditorApplication.isPlaying));
            sb.Append(",\"paused\":").Append(B(EditorApplication.isPaused));
            sb.Append(",\"compiling\":").Append(B(EditorApplication.isCompiling));
            sb.Append(",\"selectionVersion\":").Append(selectionVersion);
            int lc; lock (logLock) lc = logCounter;
            sb.Append(",\"logCounter\":").Append(lc);
            sb.Append(",\"scenes\":[");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (i > 0) sb.Append(',');
                sb.Append("{\"name\":\"").Append(Esc(s.name)).Append("\",\"path\":\"").Append(Esc(s.path)).Append("\",\"dirty\":").Append(B(s.isDirty))
                  .Append(",\"loaded\":").Append(B(s.isLoaded)).Append(",\"roots\":").Append(s.isLoaded ? s.rootCount : 0).Append('}');
            }
            sb.Append("],\"selection\":[");
            var sel = Selection.gameObjects; int k = 0;
            foreach (var g in sel)
            {
                if (k >= 20) break;
                if (k > 0) sb.Append(',');
                sb.Append("{\"id\":\"").Append(Esc(IdOf(g))).Append("\",\"name\":\"").Append(Esc(g.name)).Append('"');
                if (k == 0) sb.Append(",\"revision\":\"").Append(Esc(InspectorRevision(g))).Append('"');
                sb.Append('}');
                k++;
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // Inspector 전체를 직렬화하지 않고 선택한 대상과 각 슬롯의 변경만 확인한다.
        static string InspectorRevision(GameObject go)
        {
            var stamp = new StringBuilder();
            AppendRevision(stamp, go);
            stamp.Append(go.activeInHierarchy ? "|on" : "|off");
            go.GetComponents(revisionComponents);
            foreach (var component in revisionComponents)
            {
                stamp.Append('|');
                if (component) AppendRevision(stamp, component);
                else stamp.Append('-'); // Missing Script 자리도 순서에 포함한다.
            }
            revisionComponents.Clear();
            return stamp.ToString();
        }

        static void AppendRevision(StringBuilder stamp, UnityEngine.Object target)
        {
#if UNITY_6000_5_OR_NEWER
            stamp.Append(target.GetEntityId().ToString());
#else
            stamp.Append(target.GetInstanceID());
#endif
            stamp.Append(':').Append(EditorUtility.GetDirtyCount(target));
        }

        // ---------- 하이어라키 ----------
        static int nodeCount;
        static string Hierarchy(int depth)
        {
            nodeCount = 0;
            var sb = new StringBuilder("{\"ok\":true,\"scenes\":[");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (i > 0) sb.Append(',');
                sb.Append("{\"name\":\"").Append(Esc(s.name)).Append("\",\"index\":").Append(i).Append(",\"roots\":[");
                if (s.isLoaded)
                {
                    var roots = s.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++) { if (r > 0) sb.Append(','); Node(sb, roots[r], depth); }
                }
                sb.Append("]}");
            }
            sb.Append("],\"truncated\":").Append(B(nodeCount >= MaxNodes)).Append('}');
            return sb.ToString();
        }
        static void Node(StringBuilder sb, GameObject go, int depth)
        {
            nodeCount++;
            sb.Append("{\"id\":\"").Append(Esc(IdOf(go))).Append("\",\"name\":\"").Append(Esc(go.name)).Append("\",\"active\":").Append(B(go.activeSelf));
            sb.Append(",\"comps\":[");
            var comps = go.GetComponents<Component>(); int c = 0;
            foreach (var comp in comps)
            {
                if (comp is Transform) continue;
                if (c++ > 0) sb.Append(',');
                sb.Append('"').Append(Esc(comp ? comp.GetType().Name : "Missing Script")).Append('"');
            }
            sb.Append("],\"childCount\":").Append(go.transform.childCount);
            if (depth > 0 && go.transform.childCount > 0 && nodeCount < MaxNodes)
            {
                sb.Append(",\"children\":[");
                for (int i = 0; i < go.transform.childCount && nodeCount < MaxNodes; i++) { if (i > 0) sb.Append(','); Node(sb, go.transform.GetChild(i).gameObject, depth - 1); }
                sb.Append(']');
            }
            sb.Append('}');
        }

        // 오브젝트 id = "씬번호:형제순서/형제순서/..." (인스턴스 ID API 에 의존하지 않음)
        static string IdOf(GameObject go)
        {
            var parts = new List<string>();
            var t = go.transform;
            while (t != null) { parts.Insert(0, t.GetSiblingIndex().ToString(CultureInfo.InvariantCulture)); t = t.parent; }
            int si = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i) == go.scene) si = i;
            return si + ":" + string.Join("/", parts);
        }
        static GameObject Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var sp = id.Split(':');
            if (sp.Length != 2 || !int.TryParse(sp[0], out int si) || si < 0 || si >= SceneManager.sceneCount) return null;
            var s = SceneManager.GetSceneAt(si);
            if (!s.isLoaded) return null;
            var idx = sp[1].Split('/');
            var roots = s.GetRootGameObjects();
            if (!int.TryParse(idx[0], out int r)) return null;
            Transform cur = null;
            foreach (var g in roots) if (g.transform.GetSiblingIndex() == r) cur = g.transform;
            for (int i = 1; cur != null && i < idx.Length; i++)
            {
                if (!int.TryParse(idx[i], out int k) || k < 0 || k >= cur.childCount) return null;
                cur = cur.GetChild(k);
            }
            return cur ? cur.gameObject : null;
        }
        static string PathOf(GameObject go)
        {
            var sb = new StringBuilder(go.name);
            for (var t = go.transform.parent; t != null; t = t.parent) sb.Insert(0, t.name + "/");
            return sb.ToString();
        }

        static string FindByName(string q)
        {
            var sb = new StringBuilder("{\"ok\":true,\"results\":[");
            int n = 0;
            q = q.Trim().ToLowerInvariant();
            if (q.Length > 0)
            {
                for (int i = 0; i < SceneManager.sceneCount && n < 50; i++)
                {
                    var s = SceneManager.GetSceneAt(i);
                    if (!s.isLoaded) continue;
                    foreach (var root in s.GetRootGameObjects())
                        foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        {
                            if (n >= 50) break;
                            if (!t.name.ToLowerInvariant().Contains(q)) continue;
                            if (n++ > 0) sb.Append(',');
                            sb.Append("{\"id\":\"").Append(Esc(IdOf(t.gameObject))).Append("\",\"path\":\"").Append(Esc(PathOf(t.gameObject))).Append("\"}");
                        }
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // ---------- 오브젝트 자세히 (Inspector 처럼) ----------
        static string ObjectJson(GameObject go)
        {
            var sb = new StringBuilder("{\"ok\":true");
            sb.Append(",\"id\":\"").Append(Esc(IdOf(go))).Append('"');
            sb.Append(",\"name\":\"").Append(Esc(go.name)).Append('"');
            sb.Append(",\"path\":\"").Append(Esc(PathOf(go))).Append('"');
            sb.Append(",\"scene\":\"").Append(Esc(go.scene.name)).Append('"');
            sb.Append(",\"active\":").Append(B(go.activeSelf)).Append(",\"activeInHierarchy\":").Append(B(go.activeInHierarchy));
            sb.Append(",\"tag\":\"").Append(Esc(go.tag)).Append("\",\"layer\":\"").Append(Esc(LayerMask.LayerToName(go.layer))).Append('"');
            sb.Append(",\"childCount\":").Append(go.transform.childCount);
            sb.Append(",\"components\":[");
            var comps = go.GetComponents<Component>(); int c = 0;
            foreach (var comp in comps)
            {
                if (c++ > 0) sb.Append(',');
                if (!comp) { sb.Append("{\"type\":\"Missing Script\",\"missing\":true,\"props\":[]}"); continue; }
                sb.Append("{\"type\":\"").Append(Esc(comp.GetType().Name)).Append('"');
                if (comp is Behaviour b) sb.Append(",\"enabled\":").Append(B(b.enabled));
                if (comp is MonoBehaviour mb) { var ms = MonoScript.FromMonoBehaviour(mb); if (ms) sb.Append(",\"script\":\"").Append(Esc(AssetDatabase.GetAssetPath(ms))).Append('"'); }
                sb.Append(",\"props\":[");
                var so = new SerializedObject(comp);
                var it = so.GetIterator();
                bool enter = true; int p = 0;
                while (it.NextVisible(enter) && p < MaxProps)
                {
                    enter = false;
                    if (it.name == "m_Script") continue;
                    if (p++ > 0) sb.Append(',');
                    sb.Append("{\"name\":\"").Append(Esc(it.displayName)).Append("\",\"field\":\"").Append(Esc(it.name)).Append("\",\"type\":\"").Append(Esc(it.propertyType.ToString())).Append("\",\"value\":\"").Append(Esc(Value(it))).Append('"');
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && RefId(it) == 0) sb.Append(",\"empty\":true");
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && RefId(it) != 0) sb.Append(",\"missing\":true");
                    sb.Append('}');
                }
                sb.Append("]}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        static string Value(SerializedProperty p)
        {
            var ci = CultureInfo.InvariantCulture;
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer: return p.longValue.ToString(ci);
                case SerializedPropertyType.Boolean: return p.boolValue ? "true" : "false";
                case SerializedPropertyType.Float: return p.floatValue.ToString("0.###", ci);
                case SerializedPropertyType.String: return Cut(p.stringValue, 300);
                case SerializedPropertyType.Color: return p.colorValue.ToString();
                case SerializedPropertyType.ObjectReference:
                    if (p.objectReferenceValue != null) return p.objectReferenceValue.name + " (" + p.objectReferenceValue.GetType().Name + ")";
                    return RefId(p) != 0 ? "Missing" : "None";
                case SerializedPropertyType.LayerMask: return p.intValue.ToString(ci);
                case SerializedPropertyType.Enum: return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumDisplayNames.Length ? p.enumDisplayNames[p.enumValueIndex] : p.intValue.ToString(ci);
                case SerializedPropertyType.Vector2: return p.vector2Value.ToString();
                case SerializedPropertyType.Vector3: return p.vector3Value.ToString();
                case SerializedPropertyType.Vector4: return p.vector4Value.ToString();
                case SerializedPropertyType.Vector2Int: return p.vector2IntValue.ToString();
                case SerializedPropertyType.Vector3Int: return p.vector3IntValue.ToString();
                case SerializedPropertyType.Rect: return p.rectValue.ToString();
                case SerializedPropertyType.Quaternion: return p.quaternionValue.eulerAngles.ToString();
                case SerializedPropertyType.Bounds: return p.boundsValue.ToString();
                case SerializedPropertyType.Character: return ((char)p.intValue).ToString();
                case SerializedPropertyType.ArraySize: return p.intValue.ToString(ci);
                case SerializedPropertyType.Generic: return p.isArray ? "배열 " + p.arraySize + "개" : "{...}";
                default: return p.propertyType.ToString();
            }
        }

        // ---------- 콘솔 ----------
        static string Logs(int since)
        {
            var sb = new StringBuilder("{\"ok\":true,\"logs\":[");
            lock (logLock)
            {
                int n = 0;
                foreach (var l in logs)
                {
                    if (l.i <= since) continue;
                    if (n++ > 0) sb.Append(',');
                    sb.Append("{\"i\":").Append(l.i).Append(",\"type\":\"").Append(l.type).Append("\",\"msg\":\"").Append(Esc(l.msg)).Append("\",\"stack\":\"").Append(Esc(l.stack)).Append("\",\"time\":").Append(l.time.ToString("0", CultureInfo.InvariantCulture)).Append('}');
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // ---------- 도구 ----------
        // 참조가 "비어 있음(None)"인지 "깨짐(Missing)"인지 구분용. Unity 버전에 따라 API 이름이 달라서 리플렉션으로 읽는다
        static readonly System.Reflection.PropertyInfo refIdProp = typeof(SerializedProperty).GetProperty("objectReferenceInstanceIDValue");
        static long RefId(SerializedProperty p)
        {
            try { var v = refIdProp?.GetValue(p); return v == null ? 0 : Convert.ToInt64(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }
        static int Int(string s, int d) => int.TryParse(s, out int v) ? Mathf.Clamp(v, 0, 1000000) : d;
        static string B(bool b) => b ? "true" : "false";
        static string Cut(string s, int n) => s == null ? "" : (s.Length > n ? s.Substring(0, n) + "…" : s);
        static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (ch < 32) sb.Append(' '); else sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }
    }
}
#endif
