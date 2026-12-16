using System;
using System.Collections.Generic;
using UnityEngine;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        // This instance is disabled and stepped only by the visible codex. It never
        // replaces Current, registers a combatant, or touches Camera.main / GameClock.
        const int ShowcaseLayer = 30;
        static readonly Vector2 ShowcaseCenter = new Vector2(1024, 0);
        internal const string ShowcaseGround = "B3D_Enemy_Chicken";
        internal const string ShowcaseAir = "B3D_Enemy_Bat";

        sealed class Showcase
        {
            internal TowerVisualState tower;
            internal BattleModel model;
            internal readonly BattleModel[] actors = new BattleModel[3];
            internal int count;
            internal bool flying, slowed;
            internal float distance, walk, glueDelay, hitDelay;
            internal BulletConfig bullet;
        }
        // One camera draws a strip of equally framed courtyards. A gutter
        // between the crops keeps neighbouring foliage and trails off the cards.
        const int LaneCount = TowerPresentation.GradeCount;
        const int FrameWidth = 480, Gap = 48, Stride = FrameWidth + Gap;
        const float GardenWidth = 4.5f;
        internal const int ShowcaseWidth = Stride*LaneCount-Gap;
        internal const int ShowcaseHeight = 320;

        internal static Rect ShowcaseCrop(int index) =>
            new Rect((float)(index*Stride)/ShowcaseWidth,0,(float)FrameWidth/ShowcaseWidth,1);

        readonly Showcase[] _lanes = new Showcase[LaneCount];
        float _volleyInterval, _nextVolley;

        internal static BattleStage OpenShowcase(RenderTexture target)
        {
            var root = new GameObject("Codex courtyard");
            var stage = root.AddComponent<BattleStage>();
            stage.enabled = false;
            try
            {
                stage.PrepareShowcase(target);
                return stage;
            }
            catch
            {
                stage.CloseShowcase();
                throw;
            }
        }

        void PrepareShowcase(RenderTexture target)
        {
            Cell = Configs.Global.CellSize;
            _camera = Child(transform, "Codex camera").gameObject.AddComponent<Camera>();
            _camera.targetTexture = target;
            _camera.orthographic = true;
            _camera.aspect = (float)target.width/target.height;
            _camera.nearClipPlane = .01f;
            _camera.farClipPlane = 40*Cell;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(72,103,58,255);
            _camera.cullingMask = 1 << ShowcaseLayer;
            _camera.allowHDR = false;
            _camera.useOcclusionCulling = false;
            _camera.depth = -20;

            var shader = ResLoader.Instance.Load<Shader>(BattleModelCatalog.Surface);
            if (!shader || !shader.isSupported) throw new InvalidOperationException(BattleModelCatalog.Surface);
            _flat = new Material(shader) { name = "Codex target markers" };
            _flat.SetFloat("_VertexTint",1);
            _flat.SetFloat("_Unlit",1);
            _board = Child(transform,"Courtyard");
            _units = Child(transform,"Targets");
            _defenses = Child(transform,"Tower");
            _garden.Prepare(_board,_flat);
            _garden.BuildShowcase(ShowcaseCenter,GardenWidth*Stride/FrameWidth,LaneCount);
            _fx = new BattleMesh(transform,"Codex markers",_flat,true);
            PrepareEffects();
            if (_particles == null || !_coat || !_drop || !_shell || !_rocket)
                throw new InvalidOperationException("Courtyard effects unavailable");
            SetShowcaseLayer(transform);
        }

        static void SetShowcaseLayer(Transform node)
        {
            node.gameObject.layer = ShowcaseLayer;
            for (int i=0; i<node.childCount; ++i) SetShowcaseLayer(node.GetChild(i));
        }

        internal void CloseShowcase()
        {
            if (_disposed) return;
            gameObject.SetActive(false);
            if (_camera) _camera.targetTexture = null;
            DisposeStage();
            Destroy(gameObject);
        }

        BattleModel ShowcaseModel(string key, Transform parent)
        {
            if (!_models.TryGetValue(key,out var prefab))
            {
                var go = ResLoader.Instance.Load<GameObject>(key);
                prefab = go ? go.GetComponent<BattleModel>() : null;
                if (!prefab)
                {
                    if (go) ResLoader.Instance.Release(key);
                    throw new InvalidOperationException("Missing codex model " + key);
                }
                _models.Add(key,prefab);
            }
            var actor = Instantiate(prefab,parent,false);
            SetShowcaseLayer(actor.transform);
            actor.transform.localScale = Vector3.one*Cell;
            return actor;
        }

        internal void PlayShowcase(IReadOnlyList<TowerConfig> grades)
        {
            if (grades == null || grades.Count != LaneCount || grades[0] == null)
                throw new ArgumentException("The preview needs one tower for each grade.",nameof(grades));
            var first = grades[0];
            bool mortar = first.Attack == AttackMode.Mortar;
            bool flame = first.Attack == AttackMode.Flame;
            bool missile = first.Attack == AttackMode.Missile;
            bool tesla = first.Attack == AttackMode.Tesla;
            bool flying = first.PreferAir && first.CanAttackAir;
            float inner = 0, outer = float.MaxValue;
            _volleyInterval = 0;
            for (int i=0; i<LaneCount; ++i)
            {
                var tower = grades[i];
                if (tower == null || tower.Type != first.Type || tower.Level != i+1 ||
                    tower.Raw.LevelId != first.Raw.LevelId || tower.Attack != first.Attack)
                    throw new ArgumentException("Mismatched tower grades.",nameof(grades));
                inner = Mathf.Max(inner,tower.Raw.MinRadius);
                outer = Mathf.Min(outer,tower.RadiusGrid);
                _volleyInterval = Mathf.Max(_volleyInterval,tower.CooldownSec);
            }

            Array.Clear(_events,0,_events.Length);
            _next = 0;
            ClearEffects();
            // Every grade has the same camera scale, target distance and initial
            // phase. Leave headroom for the falling lightning and the shell apex.
            float halfHeight = mortar ? 1.84f : tesla ? 1.57f : missile ? 1.53f : flame ? 1.27f : 1.35f;
            _camera.orthographicSize = halfHeight*Cell;
            _camera.transform.rotation = Quaternion.Euler(42,0,0);
            float focus = mortar ? .8f : tesla ? .94f : flying ? .75f : .46f;
            _camera.transform.position = BattleProjection.ToWorld(ShowcaseCenter,focus*Cell)
                - _camera.transform.forward*(12*Cell);
            float viewWidth = 2*_camera.orthographicSize*FrameWidth/ShowcaseHeight;
            float spacing = viewWidth*Stride/FrameWidth;
            _board.localScale = Vector3.one*(viewWidth/GardenWidth);
            float distance = Mathf.Clamp(outer*.83f,inner+.15f,mortar ? 2.86f : 2.46f);
            int targets = mortar || flame ? 3 : 1;
            for (int i=0; i<LaneCount; ++i)
            {
                float x = (i-(LaneCount-1)*.5f)*spacing - (distance*.5f+(targets==3 ? .14f : 0))*Cell;
                Vector2 position = ShowcaseCenter+Vector2.right*x;
                PrepareLane(i,grades[i],position,distance,targets,flying);
            }
            _nextVolley = .14f;
        }

        void PrepareLane(int index,TowerConfig config,Vector2 position,float distance,int count,bool flying)
        {
            var bullet = Configs.GetBullet(config.BulletId);
            if (bullet == null) throw new InvalidOperationException("Missing codex bullet " + config.BulletId);
            var s = _lanes[index];
            // Replaying the same set resets its poses and flight data in place.
            if (s == null || s.tower.Config.ResName != config.ResName || s.count != count || s.flying != flying)
            {
                if (s != null)
                {
                    Retire(s.model);
                    foreach (var actor in s.actors) Retire(actor);
                }
                s = _lanes[index] = new Showcase { count = count, flying = flying };
                s.model = ShowcaseModel(BattleModelCatalog.Key(config.ResName),_defenses);
                for (int i=0; i<count; ++i)
                    s.actors[i] = ShowcaseModel(flying ? ShowcaseAir : ShowcaseGround,_units);
            }
            s.slowed = false;
            s.walk = s.glueDelay = s.hitDelay = 0;
            s.bullet = bullet;
            s.distance = distance;
            s.tower = new TowerVisualState
            {
                Config = config, Position = position, Aim = Vector2.right, IsTracking = true
            };
            s.model.transform.position = BattleProjection.ToWorld(position);
            s.model.Aim(s.tower,1);
            for (int i=0; i<count; ++i)
                s.actors[i].ResetActor(TargetPoint(s,i),Vector2.left,Cell);

            void Retire(BattleModel model)
            {
                if (!model) return;
                model.gameObject.SetActive(false);
                Destroy(model.gameObject);
            }
        }

        Vector2 TargetPoint(Showcase s, int i)
        {
            // Small motion about a fixed centre makes tracking visible. Keep the
            // group inside the real cone, and leave room to see a fixed shell mark.
            float sway = s.count == 1 ? .48f : .093f;
            float sign = i == 0 ? 0 : i == 1 ? -1 : 1;
            float x = s.distance + .115f*Mathf.Cos(s.walk) - (i == 0 ? 0 : .147f);
            float z = -.11f + sway*Mathf.Sin(s.walk) + sign*(s.tower.Config.Attack == AttackMode.Flame ? .49f : .575f);
            return s.tower.Position + new Vector2(x,z)*Cell;
        }

        internal void StepShowcase(float delta)
        {
            if (_disposed || _lanes[0] == null) return;
            float dt = Mathf.Clamp(delta,0,.05f);
            var shadows = _garden.ActorShadows;
            shadows.Clear();
            _fx.Clear();
            BeginEffects(dt);

            // Start volleys together, but let each missile, effect and slow use
            // its own grade data. Never start a new volley over a previous flight.
            _nextVolley -= dt;
            bool ready = _nextVolley <= 0;
            foreach (var s in _lanes)
            {
                AdvanceLane(s,dt,shadows);
                if (s.tower.Flight.Active) ready = false;
            }
            if (ready)
            {
                foreach (var s in _lanes) FireLane(s);
                _nextVolley = Mathf.Max(0,_nextVolley+_volleyInterval);
            }
            foreach (var s in _lanes)
            {
                s.model.Aim(s.tower,dt);
                shadows.Shadow(s.model.transform.position + new Vector3(.088f,.008f,.045f)*Cell,
                    .54f*Cell,.49f*Cell,.63f);
                DrawTowerEffects(s.tower,s.model,dt,s.actors[0]);
            }
            DrawFeedback(dt,_lanes);
            shadows.Flush();
            _fx.Flush();
            _particles?.Flush();
        }

        void AdvanceLane(Showcase s,float dt,BattleMesh shadows)
        {
            var config = s.tower.Config;
            s.walk += dt*1.72f*(s.slowed ? 1-config.EffectValue : 1);
            Vector2 target = TargetPoint(s,0);
            s.tower.Aim = (target-s.tower.Position).normalized;
            s.tower.FlameTime = Mathf.Max(0,s.tower.FlameTime-dt);
            if (s.glueDelay > 0 && (s.glueDelay -= dt) <= 0) s.slowed = true;
            if (s.hitDelay > 0 && (s.hitDelay -= dt) <= 0) s.actors[0].Impact();
            for (int i=0; i<s.count; ++i)
            {
                Vector2 p = TargetPoint(s,i);
                s.actors[i].PoseActor(p,s.flying,s.slowed,1,dt,Cell);
                float r = (s.flying ? .25f : .30f)*Cell;
                shadows.Shadow(BattleProjection.ToWorld(p,.015f*Cell),r,r*.82f,s.flying ? .31f : .54f);
            }
            if (s.slowed) Slime(s.actors[0].HitAnchor.position);
            if (s.tower.Flight.Active) AdvanceShowcaseShot(s,target,dt);
        }

        void FireLane(Showcase s)
        {
            var config = s.tower.Config;
            var mode = config.Attack;
            Vector2 target = TargetPoint(s,0);
            EmitShot(s.model,s.tower,mode,s.actors[0].HitAnchor.position);
            s.tower.FireCount++;
            switch (mode)
            {
                case AttackMode.Mortar:
                case AttackMode.Missile:
                    s.tower.Flight = new BaseTower.Shot
                    {
                        point = target, position = s.tower.Position, remaining = config.FlightSeconds,
                        bullet = s.bullet
                    };
                    break;
                case AttackMode.Glue:
                    s.glueDelay = .11f;
                    break;
                case AttackMode.Flame:
                    s.tower.FlameTime = config.CooldownSec;
                    float limit = Mathf.Cos(config.Raw.ConeDegrees*.5f*Mathf.Deg2Rad);
                    for (int i=0; i<s.count; ++i)
                    {
                        Vector2 offset = TargetPoint(s,i)-s.tower.Position;
                        if (offset.magnitude <= config.RadiusWorld && Vector2.Dot(offset.normalized,s.tower.Aim) >= limit)
                            s.actors[i].Impact();
                    }
                    break;
                case AttackMode.Gatling:
                    s.hitDelay = .09f;
                    break;
                default:
                    s.actors[0].Impact();
                    break;
            }
        }

        void AdvanceShowcaseShot(Showcase s, Vector2 target, float dt)
        {
            ref var shot = ref s.tower.Flight;
            int grade = s.tower.Config.Level;
            if (s.tower.Config.Attack == AttackMode.Missile)
            {
                shot.position = Vector2.MoveTowards(shot.position,target,s.bullet.Speed*dt);
                if (shot.position != target) return;
                MissileContact(s.actors[0].HitAnchor.position,grade);
                s.actors[0].Impact();
            }
            else
            {
                shot.remaining -= dt;
                if (shot.remaining > 0) return;
                float radius = s.bullet.AoeRadius*Cell;
                ShellImpact(shot.point,radius,grade);
                for (int i=0; i<s.count; ++i)
                    if (Vector2.Distance(shot.point,TargetPoint(s,i)) <= radius) s.actors[i].Impact();
            }
            shot = default;
        }
    }
}
