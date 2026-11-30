using FootballLegends.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace FootballLegends.View
{
    /// <summary>
    /// Penalti sahnasi: o'sha stadion, darvoza +x chetida. Penalti koordinatalari
    /// <see cref="Conv.PenaltyToWorld"/> orqali dunyoga o'tkaziladi.
    /// </summary>
    public sealed class PenaltyView : MonoBehaviour
    {
        private PenaltyEngine _game;
        private World _world;
        private PlayerRig _keeper, _shooter;
        private Transform _ball;
        private TrailRenderer _trail;
        private Transform _reticle;
        private LineRenderer _path;
        private float _kick;
        private float _stride;
        private float _shake;
        private float _excitement;

        public static PenaltyView Create(World world, PenaltyEngine game)
        {
            var go = new GameObject("Penalty View");
            go.transform.SetParent(world.Root, false);
            var view = go.AddComponent<PenaltyView>();
            view.Init(world, game);
            return view;
        }

        private void Init(World world, PenaltyEngine game)
        {
            _world = world;
            _game = game;
            _keeper = PlayerRig.Create(transform, Kit.Away(true), 1, "Keeper");
            _shooter = PlayerRig.Create(transform, Kit.Home(false), 2, "Shooter");
            // Zarba beruvchi to'pning chap-orqasida, darvozaga qarab turadi.
            _shooter.transform.localPosition = Conv.PenaltyToWorld(new V3(-1.25, 0, 7.4));
            _shooter.transform.localRotation = Quaternion.Euler(0, 125, 0);

            var ballGo = MaterialKit.Primitive(PrimitiveType.Sphere, transform, MaterialKit.Textured(Textures.Ball(), 0.55f), "Ball");
            _ball = ballGo.transform;
            _ball.localScale = Vector3.one * (float)(Pitch.BallRadius * 2 * 1.2);
            _trail = ballGo.AddComponent<TrailRenderer>();
            _trail.time = 0.2f;
            _trail.widthMultiplier = 0.18f;
            _trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            _trail.sharedMaterial = MaterialKit.Unlit;
            _trail.startColor = new Color(1, 0.85f, 0.2f, 0.8f);
            _trail.endColor = new Color(1, 1, 1, 0);

            _reticle = BuildReticle();
            _path = new GameObject("Aim Path").AddComponent<LineRenderer>();
            _path.transform.SetParent(transform, false);
            _path.positionCount = 16;
            _path.widthMultiplier = 0.05f;
            _path.sharedMaterial = MaterialKit.Unlit;
            _path.startColor = new Color(0.96f, 0.77f, 0.1f, 0.9f);
            _path.endColor = new Color(0.96f, 0.77f, 0.1f, 0.2f);
            _path.shadowCastingMode = ShadowCastingMode.Off;

            game.Kick += _ => _kick = 1;
            game.Result += r =>
            {
                if (r != ShotResult.Goal) return;
                _world.Goals[0].Ripple(Conv.PenaltyToWorld(game.Ball.Pos));
                _excitement = 1;
                _shake = 1;
            };
        }

        private Transform BuildReticle()
        {
            var root = new GameObject("Reticle").transform;
            root.SetParent(transform, false);
            void Circle(float radius, float width, Color c)
            {
                var line = new GameObject("Circle").AddComponent<LineRenderer>();
                line.transform.SetParent(root, false);
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = 40;
                line.widthMultiplier = width;
                line.sharedMaterial = MaterialKit.Unlit;
                line.startColor = line.endColor = c;
                for (var i = 0; i < 40; i++)
                {
                    var a = i / 40f * Mathf.PI * 2;
                    // Nishon darvoza tekisligida (dunyo y–z).
                    line.SetPosition(i, new Vector3(0, Mathf.Sin(a) * radius, Mathf.Cos(a) * radius));
                }
            }
            Circle(0.2f, 0.05f, Hex.Color("#F5C518"));
            Circle(0.34f, 0.025f, Color.white);
            return root;
        }

        /// <summary>Ekran nuqtasini darvoza tekisligidagi (penalti x, y) nuqtaga aylantiradi.</summary>
        public bool ScreenToGoal(Vector2 screen, out double x, out double y)
        {
            var ray = _world.Camera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.left, new Vector3((float)Pitch.HalfLength, 0, 0));
            if (plane.Raycast(ray, out var distance))
            {
                var hit = ray.GetPoint(distance);
                x = -hit.z;
                y = hit.y;
                return true;
            }
            x = y = 0;
            return false;
        }

        public void Render(float dt)
        {
            var previous = _ball.localPosition;
            _ball.localPosition = Conv.PenaltyToWorld(_game.Ball.Pos);
            var travel = _ball.localPosition - previous;
            if (travel.magnitude > 2) _trail.Clear();
            else if (travel.sqrMagnitude > 1e-6f) _ball.Rotate(Vector3.Cross(Vector3.up, travel.normalized), travel.magnitude / 0.13f * Mathf.Rad2Deg, Space.World);
            _trail.emitting = _game.Phase == PenaltyPhase.Flying;

            var k = _game.Keeper;
            var idle = _game.Phase == PenaltyPhase.Ready || _game.Phase == PenaltyPhase.Aiming;
            _keeper.transform.localPosition = Conv.PenaltyToWorld(new V3(k.X, k.High ? k.Dive * 0.55 : 0, 0.15));
            _keeper.transform.localRotation = Quaternion.Euler(0, -90, 0);
            _stride += dt * 7;
            // Darvozabon bizga qaragan: uning o'ng tomoni bizning chapimiz.
            _keeper.Apply(new Pose { Stride = _stride, Run = idle ? 0.12f : 0, Dive = -(float)(k.Dive * k.Dir), Cheer = idle ? 0.3f : 0 });

            _kick = Mathf.Max(0, _kick - dt * 2.5f);
            _shooter.Apply(new Pose { Kick = _kick, Cheer = _game.LastResult == ShotResult.Goal ? 1 : 0 });

            _reticle.gameObject.SetActive(idle);
            _path.enabled = _game.Phase == PenaltyPhase.Aiming;
            if (idle)
            {
                _reticle.localPosition = Conv.PenaltyToWorld(_game.Aim) + Vector3.left * 0.05f;
                var charge = _game.Phase == PenaltyPhase.Aiming ? (float)((_game.Power - PenaltyEngine.MinPower) / (1 - PenaltyEngine.MinPower)) : 0;
                _reticle.localScale = Vector3.one * (1 + charge * 0.35f + Mathf.Sin(Time.time * 6) * 0.04f);
                for (var i = 0; i < _path.positionCount; i++)
                {
                    var t = (i + 1) / (float)(_path.positionCount + 1);
                    var from = _game.Ball.Pos;
                    var p = new V3(from.X + (_game.Aim.X - from.X) * t, from.Y + (_game.Aim.Y - from.Y) * t + Mathf.Sin(t * Mathf.PI) * 0.35, from.Z * (1 - t));
                    _path.SetPosition(i, Conv.PenaltyToWorld(p));
                }
            }

            // Kamera zarba beruvchi ortida; parvozda to'pni sal kuzatadi.
            _shake = Mathf.Max(0, _shake - dt * 2);
            var follow = _game.Phase == PenaltyPhase.Flying || _game.Phase == PenaltyPhase.Result;
            var cam = _world.Camera.transform;
            var side = follow ? Mathf.Clamp((float)_game.Ball.Pos.X * 0.18f, -1, 1) : 0;
            var distance = follow ? 10f : 11.2f;
            var desired = Conv.PenaltyToWorld(new V3(side, 2.2, distance));
            cam.position = Vector3.Lerp(cam.position, desired, 1 - Mathf.Exp(-4 * dt));
            var jitter = Mathf.Sin(Time.time * 80) * _shake * 0.08f;
            cam.LookAt(Conv.PenaltyToWorld(new V3(side * 0.5 + jitter, 1.15, 0)));

            _excitement = Mathf.Max(0, _excitement - dt * 0.5f);
            _world.Animate(Time.time, _excitement);
        }

        /// <summary>Kamerani darhol o'z joyiga qo'yadi (sahna ochilganda).</summary>
        public void SnapCamera()
        {
            var cam = _world.Camera.transform;
            cam.position = Conv.PenaltyToWorld(new V3(0, 2.2, 11.2));
            cam.LookAt(Conv.PenaltyToWorld(new V3(0, 1.15, 0)));
        }
    }
}
