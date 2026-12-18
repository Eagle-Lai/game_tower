using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FTProject
{
    /// <summary>A level's Maya mesh instances in cell space. The logic board remains flat XY.</summary>
    internal sealed partial class BattleGarden : IDisposable
    {
        readonly Dictionary<string, Mesh> parts = new Dictionary<string, Mesh>();
        readonly List<string> handles = new List<string>();
        Transform root, foreground;
        Material meadow, paint, foliage, shade;
        BattleMesh shadeBatch, nearShade, signs;
        // Selection geometry uses the same alpha blending, with zero UV for a solid tint.
        public Material OverlayMaterial => shade;
        public BattleMesh ActorShadows { get; private set; }
        float halfWidth, halfDepth, pitch, northGate, peachX;
        bool placing;
        Vector4 entrance, exit;
        static readonly int Grid = Shader.PropertyToID("_Grid");
        const float Span = 80f;

        // Capture previews from the same asset paths without borrowing any running level's handles.
        public void Prepare(Transform parent, Material overlay, Func<string, Type, Object> preview = null)
        {
            root = parent;
            T Load<T>(string key) where T : Object
            {
                T asset;
                if (preview != null) asset = preview(ResTable.Get(key).EditorPath, typeof(T)) as T;
                else
                {
                    asset = ResLoader.Instance.Load<T>(key);
                    if (asset) handles.Add(key);
                }
                if (!asset || asset is Shader s && !s.isSupported)
                    throw new InvalidOperationException("Missing or unsupported garden resource " + key);
                return asset;
            }

            var kit = Load<GameObject>(BattleModelCatalog.Garden);
            foreach (var part in kit.GetComponentsInChildren<MeshFilter>(true))
                if (part.sharedMesh) parts.Add(part.name, part.sharedMesh);
            foreach (var id in new[] { "Lawn", "Pine", "CloudPine", "Peach", "PineLeaves",
                "CloudPineLeaves", "PeachLeaves", "ShrubLeaves", "Bamboo", "Rocks", "Pebbles",
                "Flowers", "Verge", "Elder", "ElderLeaves", "Petals", "GardenWall", "Paifang", "CornerTower", "Lantern", "JadeSeal",
                "CinnabarSeal", "Pavers" })
                if (!parts.ContainsKey(id)) throw new InvalidOperationException("Garden mesh missing " + id);

            var grass = Load<Texture2D>(BattleModelCatalog.Grass);
            var leaves = Load<Texture2D>(BattleModelCatalog.Leaves);
            meadow = new Material(Load<Shader>(BattleModelCatalog.Meadow)) { name = "Spring lawn", mainTexture = grass };
            paint = new Material(Load<Shader>(BattleModelCatalog.Paint)) { name = "Painted wood and stone", enableInstancing = true };
            foliage = new Material(paint) { name = "Garden canopies", mainTexture = leaves };
            foliage.SetFloat("_Foliage", 1);
            shade = new Material(Load<Shader>(BattleModelCatalog.Shade)) { name = "Garden shade" };
            shadeBatch = new BattleMesh(root, "Courtyard shadows", shade);
            signs = new BattleMesh(root, "Map details", overlay);
            if (preview == null) ActorShadows = new BattleMesh(parent.parent, "Contact shadows", shade, true);
            foreground = new GameObject("Foreground").transform;
            foreground.SetParent(root, false);
            nearShade = new BattleMesh(foreground, "Near wall shadows", shade);
        }

        public void Dispose()
        {
            shadeBatch?.Dispose();
            nearShade?.Dispose();
            signs?.Dispose();
            ActorShadows?.Dispose();
            Release(meadow); Release(paint); Release(foliage); Release(shade);
            foreach (string key in handles) ResLoader.Instance.Release(key);
            handles.Clear();
            parts.Clear();

            void Release(Material material)
            {
                if (!material) return;
                if (Application.isPlaying) Object.Destroy(material);
                else Object.DestroyImmediate(material);
            }
        }

        void Put(string name, float x, float z, float size = 1f, float angle = 0, float y = 0,
            float length = 1f, float width = 1f, bool front = false)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(front ? foreground : root, false);
            t.localPosition = new Vector3(x, y, z);
            t.localRotation = Quaternion.Euler(0, angle, 0);
            t.localScale = new Vector3(length * size, size, width * size);
            go.AddComponent<MeshFilter>().sharedMesh = parts[name];
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = name == "Lawn" ? meadow :
                name.EndsWith("Leaves", StringComparison.Ordinal) ? foliage : paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            switch (name)
            {
                case "ShrubLeaves":
                    Shadow(x+.13f*size,z-.07f*size,.78f*size*length,.57f*size*width,.49f,front);
                    break;
                case "Rocks":
                    Shadow(x+.08f*size,z-.05f*size,.63f*size*length,.58f*size*width,.66f);
                    break;
                case "Bamboo":
                    Shadow(x+.33f*size,z-.14f*size,1.07f*size,.47f*size,.32f);
                    break;
                case "Pebbles":
                case "Flowers":
                    Shadow(x+.04f*size,z-.03f*size,.4f*size,.33f*size,.32f);
                    break;
                case "CornerTower":
                    Shadow(x+.21f*size,z-.15f*size,1.05f*size,.98f*size,.65f);
                    break;
            }
        }

        void Shadow(float x, float z, float rx, float rz, float opacity, bool front=false)
            => (front ? nearShade : shadeBatch).Shadow(new Vector3(x, .004f, z), rx, rz, opacity);

        // Boundary portals cut the wall or tree line. Interior portals have a zero normal.
        Vector4 Portal(int row, int col)
        {
            int dx = col == 0 ? -1 : col == halfWidth * 2 - 1 ? 1 : 0;
            int dz = dx != 0 ? 0 : row == 0 ? 1 : row == halfDepth * 2 - 1 ? -1 : 0;
            return new Vector4(col + .5f - halfWidth, halfDepth - row - .5f, dx, dz);
        }

        // The camera captures three adjacent crops. Repeat the scenery around
        // each centre and put the joins in the unused gaps between the cards.
        internal void BuildShowcase(Vector2 center, float spacing, int count)
        {
            root.position = BattleProjection.ToWorld(center);
            meadow.SetVector("_Board", new Vector4(4,3,spacing,12));
            for (int i=0; i<count; ++i)
            {
                float x = (i-(count-1)*.5f)*spacing;
                Put("Lawn",x,0,length:spacing,width:12);
                for (int side=-1; side<=1; side+=2)
                {
                    Put("Rocks", x+side*2.15f, 2.18f, .68f, side*34);
                    Put("Bamboo", x+side*2.38f, 2.69f, .74f, side*18);
                    Put("ShrubLeaves", x+side*1.91f, 2.57f, .89f, side*63);
                    Put("Flowers", x+side*1.61f, 2.19f, .69f, side*43);
                    Put("Verge", x+side*2.2f, -1.52f, .71f, side*56);
                    Put("Pebbles", x+side*1.73f, -1.38f, .63f, side*26);
                    Put("Flowers", x+side*1.95f, -1.24f, .47f, side*14);
                }
                Put("Petals",x-.51f,1.53f,.54f);
            }
            shadeBatch.Flush();
        }

        public void Build(LevelMapConfig map, float size, Vector2 center, float viewPitch)
            => Build(map.Rows, map.Cols, map.GetCell, map.HasAirSpawn ? map.AirSpawnRow * map.Cols + map.AirSpawnCol : -1,
                size, center, viewPitch);

        public void Build(int rows, int cols, Func<int,int,char> tile, int air, float size, Vector2 center, float viewPitch,
            bool guard = false)
        {
            halfWidth = cols * .5f;
            halfDepth = rows * .5f;
            root.position = BattleProjection.ToWorld(center);
            root.localScale = Vector3.one * size;
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                float x = c + .5f - halfWidth;
                float z = halfDepth - r - .5f;
                switch (BoardGeometry.ParseCell(tile(r, c)))
                {
                    case CellType.Spawn: entrance = Portal(r, c); break;
                    case CellType.End: exit = Portal(r, c); break;
                    case CellType.Obstacle:
                        Put("Rocks", x, z-.04f, .78f, (r * 17 + c * 79) % 360, length:1.18f, width:1.12f);
                        break;
                    case CellType.Hole:
                        signs.Rect(new Vector3(x,.012f,z), .98f, .98f, new Color32(35,64,65,255));
                        signs.Rect(new Vector3(x,.014f,z), .83f, .83f, new Color32(55,124,120,255));
                        break;
                    case CellType.Decor:
                        Put("Flowers", x, z, .62f);
                        Put("Pebbles", x, z, .88f);
                        break;
                }
                if (r * cols + c == air)
                    AirMark(x, z);
            }

            meadow.SetVector("_Board", new Vector4(halfWidth, halfDepth, Span, Span));
            meadow.SetVector("_StartGate", entrance);
            meadow.SetVector("_EndGate", exit);
            Put("Lawn", 0, 0, length: Span, width: Span);
            if (guard) BuildGuardWall();
            else Gates();
            NorthernWall();
            Grove();
            EastWall();
            Foreground();
            Background();
            SetView(viewPitch, false);
            shadeBatch.Flush();
            nearShade.Flush();
            signs.Flush();
        }

        public void SetView(float angle, bool isPlacing)
        {
            if (placing != isPlacing)
            {
                placing = isPlacing;
                meadow.SetFloat(Grid, isPlacing ? 1 : 0);
            }
            if (Mathf.Approximately(angle, pitch)) return;
            pitch = angle;
            // Move the near scenery by its projected height. Last row stays unobstructed.
            foreground.localPosition = Vector3.back * (1.18f / Mathf.Tan(angle * Mathf.Deg2Rad));
        }

        void AirMark(float x, float z)
        {
            var p = new Vector3(x, .073f, z);
            var ink = new Color32(21,76,86,255);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = p + .22f * Vector3.forward;
                Vector3 b = p + new Vector3(.29f*side, 0, -.09f);
                Vector3 c = p + new Vector3(.063f*side, 0, -.044f);
                signs.Stripe(a, b, .117f, ink);
                signs.Stripe(b, c, .095f, ink);
                signs.Stripe(a + Vector3.up*.02f, b + Vector3.up*.02f, .058f, BattleStage.Ice);
            }
        }

        void Gates()
        {
            var axis = new Vector2(exit.x - entrance.x, exit.y - entrance.y);
            float angle = Mathf.Atan2(axis.x, axis.y) * Mathf.Rad2Deg;
            Put("JadeSeal", entrance.x, entrance.y, .94f, angle);
            Put("CinnabarSeal", exit.x, exit.y, .94f);
            Dress(entrance, exit);
            Dress(exit, entrance);

            void Dress(Vector4 portal, Vector4 other)
            {
                Shadow(portal.x, portal.y, .5f, .5f, .39f);
                if (portal.z == 0) return;
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = portal.y + side*.93f;
                    if (Mathf.Abs(z) > halfDepth + .6f) continue;
                    if (portal.z == other.z && Mathf.Abs(z-other.y) < 1.2f && side < 0) continue;
                    float x = portal.x + portal.z*1.40f;
                    if (portal.z > 0)
                    {
                        Put("Lantern", x, z, .87f, 86);
                        Shadow(x+.13f, z-.09f, .38f, .28f, .55f);
                    }
                    // A loose blade edge along both approaches, clear of the endpoint seals.
                    Put("Verge", portal.x+.43f*portal.z, portal.y+.64f*side,
                        .92f, -17*portal.z*side, length:1.27f);
                    Put("Verge", portal.x+1.64f*portal.z, portal.y+1.03f*side,
                        .84f, -14*portal.z*side, length:1.4f);
                }
            }
        }

        void WallRun(float from, float to, float fixedPosition, bool east, bool front = false)
        {
            float distance = to - from;
            if (distance < .44f) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(distance / 2));
            float step = distance / count;
            for (int i = 0; i < count; i++)
            {
                float u = from + (i+.5f)*step;
                float x = east ? fixedPosition : u;
                float z = east ? u : fixedPosition;
                Put("GardenWall", x, z, 1, east ? 90 : 0, length: step*.5f, front:front);
                Shadow(x+.08f,z-.18f,east ? .64f : step*.88f,east ? step*.87f : .72f,.49f,front);
            }
        }

        void NorthernWall()
        {
            float z = halfDepth + 1.15f;
            bool hasGate = entrance.w > 0 || exit.w > 0;
            northGate = hasGate ? (entrance.w > 0 ? entrance.x : exit.x) : -.39f*halfWidth;
            float start = Mathf.Min(-.50f*halfWidth, northGate-1.81f);
            float end = halfWidth + 1.07f;
            meadow.SetFloat("_NorthGate", northGate);

            // Overlapping crowns behind the white wall break its silhouette on tall displays.
            for (int i = 0; i < 13; i++)
            {
                float x = Mathf.Lerp(-halfWidth-1.36f,halfWidth+1.62f,i/12f);
                if (hasGate && Mathf.Abs(x-northGate)<1.22f) continue;
                Put("ShrubLeaves", x,z+1.68f+.29f*Mathf.Sin(i*5),1.63f+.27f*(i%3),i*72,
                    length:1.30f, width:1.27f);
            }

            WallRun(start, northGate-.68f, z, false);
            WallRun(northGate+.68f, end, z, false);
            Put("Paifang", northGate, z-.14f, .86f);
            Shadow(northGate+.25f,z-.31f,1.48f,.94f,.45f);
            for (int i = 0; i < 2; i++)
            {
                float step = z-.18f-i*.30f;
                Put("Pavers",northGate,step,.96f,(i-.5f)*6,-.016f);
                Shadow(northGate+.03f,step-.026f,.49f,.23f,.47f);
            }
            for (float x = northGate+2.17f; x < end-1.70f; x+=2.85f)
                Put("Lantern",x,z-.31f,.71f);

            peachX = start-.41f;
            Tree("Peach",peachX,z-.44f,.92f,-14);
            Put("Petals",peachX,z-.77f,1.15f,9);
            Put("Bamboo",start+.29f,z-.32f,.61f);
            Put("Bamboo",end-1.51f,z-.37f,.83f,21);
            Put("Rocks",end-1.73f,z-.54f,.94f);
            for (int i=0; i<15; i++)
            {
                float x = Mathf.Lerp(-halfWidth-.54f,end-1.37f,i/14f);
                if (Mathf.Abs(x-northGate)<1.04f || Mathf.Abs(x-start)<.87f) continue;
                float row = z-.53f+.11f*Mathf.Cos(i*7);
                Put("Verge",x,row-.12f,1f,i%2*180);
                if (i%5==0 || i%5==3) Put("Flowers",x,row,.83f,i*37);
                if (i%5==1)
                {
                    Put("ShrubLeaves",x-.13f,row,.81f,i*73);
                    Put("ShrubLeaves",x+.27f,row-.08f,.51f,i*49);
                    Put("Pebbles",x+.61f,row-.24f,.86f);
                }
            }
        }

        void EastWall()
        {
            float x = halfWidth + 1.07f;
            float from = -halfDepth-2.65f;
            // Split runs at actual east-side portals, including two portals on one edge.
            var lower = entrance.y < exit.y ? entrance : exit;
            var upper = entrance.y < exit.y ? exit : entrance;
            void Cut(Vector4 portal)
            {
                if (portal.z != 1) return;
                WallRun(from,portal.y-.98f,x,true);
                from = portal.y+.98f;
            }
            Cut(lower); Cut(upper);
            WallRun(from,halfDepth+1.15f,x,true);
            Put("CornerTower",x,halfDepth+1.14f,1.02f);
            if (!AtOpening(1,-halfDepth+.12f,1.32f))
                Put("CornerTower",x,-halfDepth+.12f,.94f,90);

            for (int i=0;i<12;i++)
            {
                float z = Mathf.Lerp(-halfDepth-1.48f,halfDepth+.04f,i/11f);
                if (!AtOpening(1,z,1.03f))
                {
                    Put("Verge",x-.63f,z,.94f,i%2==0 ? 90 : -90);
                    if (i%4==0) Put("Lantern",x-.21f,z,.72f,72);
                    if (i==1 || i==9) Put("Bamboo",x-.51f,z,.66f,75);
                    if (i%3==0) Put("ShrubLeaves",x-.49f,z,.61f,115*i);
                    if (i%3==1) Put("Flowers",x-.66f,z,.84f,115*i);
                }
                if (i%2==0 && !AtOpening(1,z,1.23f))
                    Put("ShrubLeaves",x+1.4f,z,1.87f,i*31,length:1.14f);
            }
            Tree("CloudPine",x+1.67f,halfDepth+.81f,1.07f,17);
            Tree("Peach",x+.55f,-halfDepth-2.62f,.96f,20);
            Put("Petals",x-.35f,-halfDepth-1.92f,.89f,180);
        }

        bool AtOpening(int side, float coordinate, float spacing)
        {
            return entrance.z == side && Mathf.Abs(entrance.y-coordinate)<spacing ||
                   exit.z == side && Mathf.Abs(exit.y-coordinate)<spacing;
        }

        void Tree(string species, float x, float z, float size, float angle, bool front=false)
        {
            Put(species, x, z, size, angle, front:front);
            Put(species+"Leaves", x, z, size, angle, front:front);
            Shadow(x+.1f*size,z-.07f*size,.63f*size,.54f*size,.53f,front);
            Shadow(x+1.15f*size,z-.06f*size,1.34f*size,.94f*size,.32f,front);
            Shadow(x+.53f*size,z-.43f*size,1.06f*size,.81f*size,.23f,front);
            if (species == "Elder")
                Shadow(x+1.44f*size,z+.47f*size,1.23f*size,.87f*size,.21f);
        }

        void Grove()
        {
            float left = -halfWidth;
            float approach = entrance.z < 0 ? entrance.y : exit.z < 0 ? exit.y : 0;
            // The oldest pine frames a western approach from behind. Its open trunk
            // and roots remain visible through the gap in the outer stand of trees.
            float elderZ = approach+.99f;
            if (elderZ < halfDepth+.24f && !AtOpening(-1,elderZ, .87f))
                Tree("Elder",left-.77f,elderZ,.85f,4);
            for (int i = 0; i < 7; i++)
            {
                float z = Mathf.Lerp(-halfDepth-1.89f,halfDepth+.25f,i/6f);
                float size = .80f + (i%3)*.077f;
                if (Mathf.Abs(z-elderZ)>1.82f && !AtOpening(-1,z,1.13f) && !AtOpening(-1,z+1.46f,1.43f))
                    Tree(i%2==1?"CloudPine":"Pine",left-size*1.32f,z,size,i*27-20);
                if (!AtOpening(-1,z,1.04f) && Mathf.Abs(z-elderZ)>.59f)
                {
                    Put(i%3==0?"Rocks":"ShrubLeaves",left-.58f,z,.76f,77*i);
                    if (i%2==1) Put("Flowers",left-.29f,z+.2f,.74f,115*i);
                    Put("Verge",left-.46f,z,.94f,-90);
                }
                if (!AtOpening(-1,z,1.34f))
                    Tree(i==1?"Peach":"Pine",left-2.54f,z-1.15f,1.13f,75*i);
            }
            for (float x=left-.24f; x<left+4.55f; x+=1.53f)
            {
                if (x>peachX-1.47f || Mathf.Abs(x-northGate)<2.21f) continue;
                Tree("CloudPine",x,halfDepth+.73f,.92f,8*x);
                if (x<left+1) Put("Rocks",x+.08f,halfDepth+.42f,.84f);
            }
            // Loose gravel echoes the painted stones without imitating obstacles.
            Put("Pebbles",left+.99f,halfDepth*.58f,.68f,27);
            Put("Pebbles",left+1.44f,-halfDepth*.61f,.52f,194);
            Put("Pebbles",halfWidth-1.26f,halfDepth*.39f,.57f,152);
        }

        bool SouthOpening(float x, float radius)
            => entrance.w<0 && Mathf.Abs(entrance.x-x)<radius ||
               exit.w<0 && Mathf.Abs(exit.x-x)<radius;

        // The 4:3 and ultrawide views see the far side of the wall. Use low
        // foliage on the outside, always leaving the through roads open.
        void Background()
        {
            for (int i=0;i<10;i++)
            {
                float x=Mathf.Lerp(-halfWidth-2.5f,halfWidth+2.5f,i/9f);
                float size=2.36f+.19f*(i%3);
                if ((entrance.w<=0 && exit.w<=0) || Mathf.Abs(northGate-x)>2.1f)
                    Put("ShrubLeaves",x,halfDepth+4.92f+.3f*Mathf.Cos(i*7),size,i*61,
                        length:1.24f,width:1.48f);
                if (!SouthOpening(x,2.16f))
                    Put("ShrubLeaves",x,-halfDepth-3.72f+.32f*Mathf.Sin(i*4),size,i*128,
                        length:1.19f,width:1.12f,front:true);
            }
            for (int side=-1;side<=1;side+=2)
            for (int i=0;i<7;i++)
            {
                float z=Mathf.Lerp(-halfDepth-2.75f,halfDepth+2.42f,i/6f);
                if (AtOpening(side,z,2.08f)) continue;
                Put("ShrubLeaves",side*(halfWidth+4.26f+.17f*(i%3)),z,2.56f,i*93+side*20,
                    length:1.45f,width:1.33f);
            }
        }

        void Foreground()
        {
            float z=-halfDepth-1.77f;
            float start=-halfWidth*.24f;
            if (entrance.w<0 || exit.w<0)
            {
                float opening=entrance.w<0 ? entrance.x : exit.x;
                WallRun(start,opening-.96f,z,false,true);
                start=opening+.96f;
            }
            WallRun(start,halfWidth+1.18f,z,false,true);
            for (int i=0;i<5;i++)
            {
                float x=Mathf.Lerp(-halfWidth-1,-halfWidth*.25f,i/4f);
                if (SouthOpening(x,1.83f)) continue;
                Tree(i==1?"Peach":i%2==1?"CloudPine":"Pine",x,z-1.18f-.25f*(i%2),
                    .93f+.081f*(i%3),i*45,true);
                Put("ShrubLeaves",x-.18f,z+.11f,.88f,53*i,front:true);
            }
        }
    }
}
