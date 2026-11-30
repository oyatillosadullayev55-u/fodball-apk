using System.Collections.Generic;
using System.Linq;
using FootballLegends.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace FootballLegends.View
{
    /// <summary>
    /// Dvigatel holatini 3D sahnaga aks ettiradi (holatni o'zgartirmaydi):
    /// o'yinchilar, to'p, belgilar, translyatsiya kamerasi va gol takrori.
    /// </summary>
    public sealed class MatchView : MonoBehaviour
    {
        private MatchEngine _engine;
        private World _world;
        private readonly List<(MatchPlayer player, PlayerRig rig, float heading)> _rigs = new List<(MatchPlayer, PlayerRig, float)>();
        private Transform _ball;
        private Transform _ballShadow;
        private TrailRenderer _trail;
        private Transform _controlledRing, _targetRing, _landingRing;
        private Vector3 _focus;
        private Vector3 _lookAt;
        private float _shake;
        private float _excitement;
        private float _celebration;
        private bool _wasCelebrating;

        public Camera Camera => _world.Camera;

        public static MatchView Create(World world, MatchEngine engine)
        {
            var go = new GameObject("Match View");
            go.transform.SetParent(world.Root, false);
            var view = go.AddComponent<MatchView>();
            view.Init(world, engine);
            return view;
        }

        private void Init(World world, MatchEngine engine)
        {
            _world = world;
            _engine = engine;
            foreach (var p in engine.Players)
            {
                var kit = p.Team == 0 ? Kit.Home(p.IsKeeper) : Kit.Away(p.IsKeeper);
                var rig = PlayerRig.Create(transform, kit, p.Index + p.Team * 5, p.Info.name);
                // Uzoq kamerada yaxshi ko'rinishi uchun sal kattaroq.
                rig.transform.localScale = Vector3.one * 1.3f;
                _rigs.Add((p, rig, (float)p.Facing));
            }

            var ballGo = MaterialKit.Primitive(PrimitiveType.Sphere, transform, MaterialKit.Textured(Textures.Ball(), 0.55f), "Ball");
            _ball = ballGo.transform;
            _ball.localScale = Vector3.one * (float)(Pitch.BallRadius * 2 * 1.8);
            _trail = ballGo.AddComponent<TrailRenderer>();
            _trail.time = 0.25f;
            _trail.widthMultiplier = 0.32f;
            _trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            _trail.sharedMaterial = MaterialKit.Unlit;
            _trail.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Hex.Color("#F5C518"), 0), new GradientColorKey(Color.white, 1) },
                alphaKeys = new[] { new GradientAlphaKey(0.85f, 0), new GradientAlphaKey(0, 1) },
            };
            _trail.emitting = false;

            _ballShadow = Ring(Color.black, 0, 0.32f, 0.5f).transform;
            _controlledRing = Ring(Hex.Color("#F5C518"), 0.55f, 0.75f, 0.95f).transform;
            _targetRing = Ring(Hex.Color("#2F80ED"), 0.5f, 0.62f, 0.9f).transform;
            _landingRing = Ring(Color.white, 0.2f, 0.28f, 0.8f).transform;

            engine.Event += OnEvent;
            // Kamera -z tomonda: foydalanuvchi jamoasi chapdan o'ngga (+x) hujum qiladi.
            _world.Camera.transform.position = new Vector3(0, 62, -90);
            _world.Camera.transform.LookAt(Vector3.zero);
        }

        private void OnDestroy()
        {
            if (_engine != null) _engine.Event -= OnEvent;
        }

        private void OnEvent(MatchEvent e)
        {
            if (e.Type != MatchEventType.Goal) return;
            var ball = _engine.Ball.Pos.ToUnity();
            var goal = ball.x > 0 ? _world.Goals[0] : _world.Goals[1];
            goal.Ripple(ball);
            _excitement = 1;
            _shake = 1;
        }

        /// <summary>Yerga yotqizilgan halqa (yoki to'liq doira).</summary>
        private GameObject Ring(Color color, float inner, float outer, float alpha)
        {
            const int segments = 48;
            var mesh = new Mesh { name = "Ring" };
            var vertices = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i <= segments; i++)
            {
                var a = i / (float)segments * Mathf.PI * 2;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                vertices.Add(dir * inner);
                vertices.Add(dir * outer);
                if (i == segments) continue;
                var k = i * 2;
                tris.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Marker");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            color.a = alpha;
            r.sharedMaterial = MaterialKit.UnlitColor(color);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public void Render(float dt)
        {
            var cheering = _engine.Phase == Phase.Goal ? _engine.LastGoal : null;
            for (var i = 0; i < _rigs.Count; i++)
            {
                var (player, rig, heading) = _rigs[i];
                rig.transform.localPosition = new Vector3((float)player.Pos.X, 0, (float)player.Pos.Z);
                // Burilish silliq: eng qisqa yoy bo'yicha.
                var target = (float)player.Facing;
                var delta = Mathf.Atan2(Mathf.Sin(target - heading), Mathf.Cos(target - heading));
                heading += delta * (1 - Mathf.Exp(-16 * dt));
                _rigs[i] = (player, rig, heading);
                rig.transform.localRotation = Quaternion.Euler(0, heading * Mathf.Rad2Deg, 0);

                var diving = player.DiveTimer > 0 ? Mathf.Sin((1 - (float)player.DiveTimer / 0.9f) * Mathf.PI) : 0;
                // DiveDir dunyo z o'qida; modelning lokal yon o'qiga o'tkaziladi.
                var localSide = -Mathf.Sin(heading) * (float)player.DiveDir;
                rig.Apply(new Pose
                {
                    Stride = (float)player.Stride,
                    Run = Mathf.Clamp01((float)player.Vel.FlatLength / 6.5f),
                    Kick = Mathf.Clamp01((float)player.KickTimer / 0.35f),
                    Tackle = Mathf.Clamp01((float)player.TackleTimer / 0.25f),
                    Dive = diving * Mathf.Sign(localSide),
                    Cheer = cheering != null && !cheering.OwnGoal && cheering.Team == player.Team ? 1 : 0,
                });
            }

            var ballPos = _engine.Ball.Pos.ToUnity();
            var lift = (float)(Pitch.BallRadius * 0.8);
            var previous = _ball.localPosition;
            _ball.localPosition = ballPos + Vector3.up * lift;
            var travel = _ball.localPosition - previous;
            var flat = new Vector3(travel.x, 0, travel.z);
            if (flat.sqrMagnitude > 1e-6f && flat.magnitude < 3)
            {
                _ball.Rotate(Vector3.Cross(Vector3.up, flat.normalized), flat.magnitude / (_ball.localScale.x * 0.5f) * Mathf.Rad2Deg, Space.World);
            }
            _trail.emitting = _engine.Ball.Vel.Length > 17 && _engine.Owner == null;
            if (travel.magnitude > 4) _trail.Clear();
            var height = Mathf.Max(0, ballPos.y - (float)Pitch.BallRadius);
            _ballShadow.localPosition = new Vector3(ballPos.x, 0.02f, ballPos.z);
            _ballShadow.localScale = Vector3.one * (1 + height * 0.3f);

            UpdateMarkers();
            UpdateCamera(dt);
            _excitement = Mathf.Max(0, _excitement - dt * 0.3f);
            _world.Animate(Time.time, _excitement);
        }

        private void UpdateMarkers()
        {
            var live = _engine.Phase == Phase.Playing || _engine.Phase == Phase.Kickoff;
            var me = _engine.Controlled;
            _controlledRing.gameObject.SetActive(live);
            _controlledRing.localPosition = new Vector3((float)me.Pos.X, 0.03f, (float)me.Pos.Z);
            _controlledRing.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 6) * 0.07f);

            var target = _engine.PassTarget;
            _targetRing.gameObject.SetActive(live && target != null);
            if (target != null) _targetRing.localPosition = new Vector3((float)target.Pos.X, 0.035f, (float)target.Pos.Z);

            // Havodagi to'p qayerga tushishini ko'rsatadi.
            _landingRing.gameObject.SetActive(_engine.Ball.Pos.Y > 0.8 && _engine.Owner == null);
            _landingRing.localPosition = new Vector3((float)_engine.Ball.Pos.X, 0.025f, (float)_engine.Ball.Pos.Z);
        }

        /// <summary>Boshqarilayotgan o'yinchining boshi ustidagi nuqta (nom yorlig'i uchun).</summary>
        public Vector3 ControlledHead => new Vector3((float)_engine.Controlled.Pos.X, 3.2f, (float)_engine.Controlled.Pos.Z);

        /// <summary>O'yin paytida translyatsiya kamerasi, goldan keyin muallif atrofida aylanadi.</summary>
        private void UpdateCamera(float dt)
        {
            var cam = _world.Camera.transform;
            var ball = _engine.Ball.Pos.ToUnity();
            _focus.x = Damp(_focus.x, Mathf.Clamp(ball.x, -40, 40), 3.2f, dt);
            _focus.z = Damp(_focus.z, Mathf.Clamp(ball.z * 0.6f, -18, 16), 2.6f, dt);
            _shake = Mathf.Max(0, _shake - dt * 1.8f);
            var jitter = Mathf.Sin(Time.time * 70) * _shake * 0.3f;
            var goal = _engine.Phase == Phase.Goal ? _engine.LastGoal : null;
            _celebration = goal != null ? _celebration + dt : 0;

            Vector3 position;
            if (goal != null && _celebration > 0.9f)
            {
                var hero = _engine.Players.FirstOrDefault(p => p.Info.name == goal.Scorer && p.Team == goal.Team) ?? _engine.Controlled;
                var angle = -Teams.AttackDir(goal.Team) * (0.95f - (_celebration - 0.9f) * 0.4f);
                var heroPos = hero.Pos.ToUnity();
                position = Vector3.Lerp(cam.position, heroPos + new Vector3(Mathf.Sin(angle) * 11, 3.6f, -Mathf.Cos(angle) * 11), 1 - Mathf.Exp(-3.5f * dt));
                _lookAt = Vector3.Lerp(_lookAt, heroPos + Vector3.up * 1.5f, 1 - Mathf.Exp(-6 * dt));
                _wasCelebrating = true;
            }
            else
            {
                var zoom = goal != null ? 0.72f : 1;
                var desired = new Vector3(_focus.x * 0.88f + jitter, 21 * zoom, _focus.z - 37 * zoom);
                if (_wasCelebrating)
                {
                    // Bayramdan qaytishda montaj "kesish".
                    _wasCelebrating = false;
                    _focus = new Vector3(ball.x, 0, ball.z * 0.6f);
                    position = new Vector3(ball.x * 0.88f, 21, _focus.z - 37);
                }
                else
                {
                    position = new Vector3(
                        Damp(cam.position.x, desired.x, 5, dt),
                        Damp(cam.position.y, desired.y, 2.4f, dt),
                        Damp(cam.position.z, desired.z, 2.8f, dt));
                }
                _lookAt = new Vector3(_focus.x + jitter, 0, _focus.z + 5);
            }
            cam.position = position;
            cam.LookAt(_lookAt);
        }

        private static float Damp(float a, float b, float lambda, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-lambda * dt));
    }
}
