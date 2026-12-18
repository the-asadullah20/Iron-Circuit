using System.IO;
using UnityEngine;
using IronCircuit.Animation;

/// <summary>
/// Batch-mode play check. It stays dormant unless Library/playcheck.flag exists,
/// so a normal game launch never takes this path.
/// </summary>
public class PlaymodeProbe : MonoBehaviour
{
    int _frames;
    float _restSum;
    float _startX;
    bool _armed;
    bool _finished;
    PlayerController _player;
    Transform _visual;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string flag = Path.Combine(Application.dataPath, "../Library/playcheck.flag");
        if (!File.Exists(flag)) return;
        File.Delete(flag);
        var go = new GameObject("PlaymodeProbe");
        DontDestroyOnLoad(go);
        go.AddComponent<PlaymodeProbe>();
    }

    void Update()
    {
        Time.timeScale = 1f;
        _frames++;
        if (!_armed && _frames >= 8)
        {
            var hud = FindAnyObjectByType<IronCircuit.UI.ArenaCombatHUD>();
            if (hud != null) hud.currentState = IronCircuit.UI.ArenaCombatHUD.MatchState.Fighting;
            _player = FindAnyObjectByType<PlayerController>();
            var enemy = FindAnyObjectByType<EnemyAIController>();
            if (_player != null)
            {
                _player.isIntroFrozen = false;
                _player.enabled = false;
                var body = _player.GetComponent<Rigidbody2D>();
                if (body != null) body.simulated = true;
            }
            if (enemy != null)
            {
                enemy.isIntroFrozen = false;
                enemy.enabled = false;
            }
            var filter = _player != null ? _player.GetComponentInChildren<MeshFilter>(true) : null;
            _visual = filter != null ? filter.transform : null;
            _startX = _player != null ? _player.transform.position.x : 0f;
            _restSum = VertexSum(_visual);
            _armed = true;
        }

        if (_armed && _player != null)
        {
            var body = _player.GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = new Vector2(4.5f, 0f);
        }

        if (_armed && _frames >= 40 && !_finished)
            Finish();
    }

    void Finish()
    {
        _finished = true;
        string result = "fail";
        try
        {
            float moved = VertexSum(_visual);
            bool mesh = _visual != null && _visual.GetComponent<MeshFilter>() != null
                && _visual.GetComponent<MeshFilter>().sharedMesh != null
                && _visual.GetComponent<MeshFilter>().sharedMesh.vertexCount > 100;
            bool deformed = mesh && Mathf.Abs(moved - _restSum) > 0.02f;
            bool traveled = _player != null && _player.transform.position.x > _startX + 0.35f;
            var rig = _player != null ? _player.GetComponent<FighterSkeletalRig>() : null;
            int count = _visual != null && _visual.GetComponent<MeshFilter>().sharedMesh != null
                ? _visual.GetComponent<MeshFilter>().sharedMesh.vertexCount : 0;
            result = "mesh=" + mesh + " verts=" + count + " deformed=" + deformed + " traveled=" + traveled
                + " rig=" + (rig != null) + " x0=" + _startX + " x1=" + (_player != null ? _player.transform.position.x : 0f)
                + " sum0=" + _restSum + " sum1=" + moved;
            File.WriteAllText(Path.Combine(Application.dataPath, "../Library/playcheck-result.txt"), result);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(mesh && deformed && traveled ? 0 : 2);
#endif
        }
        catch (System.Exception e)
        {
            File.WriteAllText(Path.Combine(Application.dataPath, "../Library/playcheck-result.txt"), e.ToString());
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(3);
#endif
        }
    }

    static float VertexSum(Transform visual)
    {
        if (visual == null) return 0f;
        var filter = visual.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return 0f;
        var verts = filter.sharedMesh.vertices;
        float sum = 0f;
        for (int i = 0; i < verts.Length; i++) sum += verts[i].x + verts[i].y;
        return sum;
    }
}
