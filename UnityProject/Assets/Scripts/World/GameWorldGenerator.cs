using System;
using UnityEngine;

namespace Eldoria
{
    public static class GameWorldGenerator
    {
        private static Texture2D dryFieldTexture;
        private static Texture2D lateriteTexture;
        private static Texture2D templeBrickTexture;
        private static Texture2D thatchTexture;
        private static Texture2D teakTexture;
        private static Texture2D tamarindTexture;
        private static Texture2D sugarPalmTexture;
        private static readonly Vector2[] MainRoadNodes = {
            new Vector2(4f,-18f), new Vector2(-7f,-60f), new Vector2(9f,-100f),
            new Vector2(34f,-140f), new Vector2(53f,-187f), new Vector2(84f,-232f),
            new Vector2(112f,-274f)
        };
        private static readonly Vector2[] VistaRoadNodes = {
            new Vector2(-42f, -32f), new Vector2(-26f, -25f), new Vector2(-10f, -17f),
            new Vector2(0f, -9f), new Vector2(13f, 0f), new Vector2(18f, 13f),
            new Vector2(8f, 21f), new Vector2(-8f, 22f), new Vector2(-18f, 20f)
        };
        private static readonly int[] BusStopNodeIndices = { 0, 4, 6 };
        private const float RoadPointLift = 0.03f;
        private const float RoadRibbonLift = 0.04f;
        private const float RoadHalfWidth = 2.7f;

        public static int MainRoadPointCount { get { return MainRoadNodes.Length; } }
        public static Vector3 MainRoadPoint(int index) { return RoadSurfacePoint(index); }

        // Start on the open main road with the village and pagoda ahead in view.
        // This keeps the camera clear of both the bazaar wall and the public cart.
        public static readonly Vector3 SpawnPoint = new Vector3(0f, GroundHeight(0f, -30f), -30f);
        public const float WorldEdge = 340f;
        // Gameplay stays inside WorldEdge, while continuous ground continues far
        // past it and rises into the distant hills visible from the play area.
        private const float TerrainEdge = 1200f;

        public static Vector3 ClampToWorldBounds(Vector3 position)
        {
            float safeEdge = WorldEdge - 12f;
            position.x = Mathf.Clamp(position.x, -safeEdge, safeEdge);
            position.z = Mathf.Clamp(position.z, -safeEdge, safeEdge);
            return position;
        }

        public static float Height(float x, float z)
        {
            float broad = Mathf.PerlinNoise((x + 860f) * 0.0032f, (z - 410f) * 0.0032f);
            float fine = Mathf.PerlinNoise((x - 225f) * 0.015f, (z + 570f) * 0.015f);
            float distance = Mathf.Sqrt(x * x + z * z);
            float foothills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(500f, 780f, distance));
            float mountainFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1030f, 1200f, distance));
            float mountainShape = Mathf.PerlinNoise((x + 370f) * 0.0018f, (z - 620f) * 0.0018f);
            float mountainDetail = Mathf.PerlinNoise((x - 540f) * 0.006f, (z + 180f) * 0.006f);
            float distantMountains = foothills * mountainFade * (18f + mountainShape * 96f + mountainDetail * 18f);
            return -0.55f + (broad - 0.5f) * 2.7f + (fine - 0.5f) * 0.65f + distantMountains;
        }

        /// <summary>Returns the walking surface, including the raised road ribbon.</summary>
        public static float GroundHeight(float x, float z)
        {
            Vector2 position = new Vector2(x, z);
            float nearestDistanceSquared = float.MaxValue;
            float roadHeight = 0f;
            for (int i = 1; i < MainRoadNodes.Length; i++)
            {
                Vector2 a = MainRoadNodes[i - 1];
                Vector2 b = MainRoadNodes[i];
                Vector2 segment = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(position - a, segment) / segment.sqrMagnitude);
                Vector2 nearest = a + segment * t;
                float distanceSquared = (position - nearest).sqrMagnitude;
                if (distanceSquared >= nearestDistanceSquared) continue;
                nearestDistanceSquared = distanceSquared;
                float aHeight = Height(a.x, a.y) + RoadPointLift + RoadRibbonLift;
                float bHeight = Height(b.x, b.y) + RoadPointLift + RoadRibbonLift;
                roadHeight = Mathf.Lerp(aHeight, bHeight, t);
            }

            return nearestDistanceSquared <= RoadHalfWidth * RoadHalfWidth
                ? roadHeight
                : Height(x, z);
        }

        public static Vector3 BusStopRoadPosition(int stopIndex)
        {
            return RoadSurfacePoint(BusStopNodeIndices[Mathf.Clamp(stopIndex, 0, BusStopNodeIndices.Length - 1)]);
        }

        public static float BusRouteSegmentLength(int fromStop, int toStop)
        {
            fromStop = Mathf.Clamp(fromStop, 0, BusStopNodeIndices.Length - 1);
            toStop = Mathf.Clamp(toStop, 0, BusStopNodeIndices.Length - 1);
            int fromNode = BusStopNodeIndices[fromStop];
            int toNode = BusStopNodeIndices[toStop];
            if (fromStop == BusStopNodeIndices.Length - 1 && toStop == 0)
                return RoadDistanceAtNode(MainRoadNodes.Length - 1);
            if (toNode >= fromNode) return RoadDistanceAtNode(toNode) - RoadDistanceAtNode(fromNode);
            return RoadDistanceAtNode(MainRoadNodes.Length - 1);
        }

        public static Vector3 BusRoutePosition(int fromStop, int toStop, float progress)
        {
            fromStop = Mathf.Clamp(fromStop, 0, BusStopNodeIndices.Length - 1);
            toStop = Mathf.Clamp(toStop, 0, BusStopNodeIndices.Length - 1);
            progress = Mathf.Clamp01(progress);
            int fromNode = BusStopNodeIndices[fromStop];
            int toNode = BusStopNodeIndices[toStop];
            float routeDistance;
            if (fromStop == BusStopNodeIndices.Length - 1 && toStop == 0)
                routeDistance = Mathf.Lerp(RoadDistanceAtNode(MainRoadNodes.Length - 1), 0f, progress);
            else
                routeDistance = Mathf.Lerp(RoadDistanceAtNode(fromNode), RoadDistanceAtNode(toNode), progress);
            return RoadSurfacePositionAtDistance(routeDistance);
        }

        private static Vector3 RoadSurfacePoint(int node)
        {
            Vector2 p = MainRoadNodes[Mathf.Clamp(node, 0, MainRoadNodes.Length - 1)];
            return new Vector3(p.x, Height(p.x, p.y) + RoadPointLift + RoadRibbonLift, p.y);
        }

        private static float RoadDistanceAtNode(int node)
        {
            float distance = 0f;
            node = Mathf.Clamp(node, 0, MainRoadNodes.Length - 1);
            for (int i = 1; i <= node; i++) distance += Vector2.Distance(MainRoadNodes[i - 1], MainRoadNodes[i]);
            return distance;
        }

        private static Vector3 RoadSurfacePositionAtDistance(float distance)
        {
            float remaining = Mathf.Clamp(distance, 0f, RoadDistanceAtNode(MainRoadNodes.Length - 1));
            for (int i = 1; i < MainRoadNodes.Length; i++)
            {
                float length = Vector2.Distance(MainRoadNodes[i - 1], MainRoadNodes[i]);
                if (remaining <= length || i == MainRoadNodes.Length - 1)
                    return Vector3.Lerp(RoadSurfacePoint(i - 1), RoadSurfacePoint(i), length > 0f ? remaining / length : 0f);
                remaining -= length;
            }
            return RoadSurfacePoint(MainRoadNodes.Length - 1);
        }

        public static GameObject Create(GameBootstrap game)
        {
            LoadReferenceTextures();
            GameObject root = new GameObject("Eldoria • Bagan temple plain");
            root.AddComponent<GameWorldRuntime>().Initialize(game);
            CreateTerrain(root.transform);
            CreateRiver(root.transform);
            CreateRoad(root.transform);
            CreateVillage(root.transform, game);
            ScatterTrees(root.transform);
            CreateReferenceVista(root.transform);
            CreateHotAirBalloons(root.transform);
            ScatterGround(root.transform);
            ScatterPickups(root.transform);
            CreateEnemies(root.transform, game);
            CreateLandmarks(root.transform);
            CreateDistantTempleSkyline(root.transform);
            CreateTransport(root.transform);
            CreatePedestrians(root.transform);
            return root;
        }

        private static void LoadReferenceTextures()
        {
            dryFieldTexture = Resources.Load<Texture2D>("Environment/BaganDryField");
            lateriteTexture = Resources.Load<Texture2D>("Environment/BaganLateriteGround");
            templeBrickTexture = Resources.Load<Texture2D>("Environment/BaganTempleBrick");
            thatchTexture = Resources.Load<Texture2D>("Environment/BaganPalmThatch");
            teakTexture = Resources.Load<Texture2D>("Environment/BaganTeakBoards");
            tamarindTexture = Resources.Load<Texture2D>("Environment/BaganTamarindTree");
            sugarPalmTexture = Resources.Load<Texture2D>("Environment/BaganSugarPalm");
        }

        private static void CreateTerrain(Transform root)
        {
            // 255 keeps the generated mesh below Unity's default 16-bit index
            // limit while retaining enough ground detail across the long vista.
            const int resolution = 255;
            int vertexCount = resolution * resolution;
            Vector3[] vertices = new Vector3[vertexCount];
            Vector2[] uv = new Vector2[vertexCount];
            int[] triangles = new int[(resolution - 1) * (resolution - 1) * 6];
            int t = 0;
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float wx = Mathf.Lerp(-TerrainEdge, TerrainEdge, (float)x / (resolution - 1));
                    float wz = Mathf.Lerp(-TerrainEdge, TerrainEdge, (float)z / (resolution - 1));
                    int i = z * resolution + x;
                    vertices[i] = new Vector3(wx, Height(wx, wz), wz);
                    uv[i] = new Vector2((float)x / (resolution - 1) * 14f, (float)z / (resolution - 1) * 14f);
                    if (x < resolution - 1 && z < resolution - 1)
                    {
                        // Keep the terrain faces pointing upward. The reversed winding
                        // leaves the collider intact but makes the visible mesh disappear.
                        triangles[t++] = i; triangles[t++] = i + resolution; triangles[t++] = i + 1;
                        triangles[t++] = i + 1; triangles[t++] = i + resolution; triangles[t++] = i + resolution + 1;
                    }
                }
            }
            Mesh mesh = new Mesh { name = "Bagan dry-zone plain" };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            GameObject terrain = new GameObject("Continuous Bagan ground to horizon • 2.4km x 2.4km");
            terrain.transform.SetParent(root, false);
            MeshFilter filter = terrain.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
            MeshRenderer renderer = terrain.AddComponent<MeshRenderer>();
            Material ground = RuntimeMaterial.Create(new Color(0.997f, 1f, 1f), 0.02f);
            ground.color = Color.white;
            ground.mainTexture = dryFieldTexture != null ? dryFieldTexture : CreateTiledTexture(
                new Color(0.45f, 0.48f, 0.23f), new Color(0.72f, 0.62f, 0.31f), new Color(0.27f, 0.38f, 0.18f), 5);
            ground.mainTextureScale = Vector2.one;
            renderer.sharedMaterial = ground;
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
            terrain.isStatic = true;
        }

        private static Material CreateRoadMaterial()
        {
            Material road = RuntimeMaterial.Create(new Color(0.999f, 1f, 1f), 0.025f);
            road.color = Color.white;
            road.mainTexture = lateriteTexture != null ? lateriteTexture : CreateTiledTexture(
                new Color(0.45f, 0.25f, 0.13f), new Color(0.78f, 0.49f, 0.27f), new Color(0.31f, 0.18f, 0.12f), 11);
            road.mainTextureScale = new Vector2(1.35f, 1.0f);
            return road;
        }

        private static Texture2D CreateTiledTexture(Color baseColor, Color sunlitColor, Color shadowColor, int seed)
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true, false);
            texture.name = "Procedural Bagan ground texture";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            float phase = seed * 0.73f;
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    // Periodic bands keep the procedural ground seamless when tiled.
                    float broad = Mathf.Sin((u * 3f + Mathf.Sin(v * 6.283f + phase) * 0.12f) * 6.283f);
                    broad = (broad * Mathf.Cos((v * 2f + phase * 0.07f) * 6.283f) + 1f) * 0.5f;
                    float grit = (Mathf.Sin((u * 19f + phase) * 6.283f) * Mathf.Cos((v * 23f - phase) * 6.283f) + 1f) * 0.5f;
                    Color color = Color.Lerp(shadowColor, baseColor, 0.59f + broad * 0.28f);
                    color = Color.Lerp(color, sunlitColor, grit * 0.08f);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply(true, true);
            return texture;
        }

        private static void CreateRiver(Transform root)
        {
            int segments = 50;
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] indices = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float z = Mathf.Lerp(285f, -300f, t);
                float x = -178f + Mathf.Sin(t * Mathf.PI * 2.25f) * 72f + t * 94f;
                Vector3 tangent = new Vector3(94f - 72f * Mathf.PI * 2.25f * Mathf.Cos(t * Mathf.PI * 2.25f) / 5.85f, 0f, -585f).normalized;
                Vector3 side = Vector3.Cross(tangent, Vector3.up).normalized * 13f;
                float y = Height(x, z) + 0.15f;
                vertices[i * 2] = new Vector3(x, y, z) - side;
                vertices[i * 2 + 1] = new Vector3(x, y + 0.08f, z) + side;
                uv[i * 2] = new Vector2(0f, t * 22f); uv[i * 2 + 1] = new Vector2(1f, t * 22f);
                if (i < segments)
                {
                    int a = i * 2;
                    int k = i * 6;
                    // Face the water surface upward so the top side renders from the bank.
                    indices[k] = a; indices[k + 1] = a + 1; indices[k + 2] = a + 2;
                    indices[k + 3] = a + 1; indices[k + 4] = a + 3; indices[k + 5] = a + 2;
                }
            }
            Mesh mesh = new Mesh { name = "Ayeyarwady river ribbon" }; mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = indices; mesh.RecalculateNormals();
            GameObject water = new GameObject("Ayeyarwady River"); water.transform.SetParent(root, false);
            water.AddComponent<MeshFilter>().sharedMesh = mesh;
            water.AddComponent<MeshRenderer>().sharedMaterial = RuntimeMaterial.Create(new Color(0.22f, 0.39f, 0.39f), 0.48f);
        }

        private static void CreateRoad(Transform root)
        {
            Vector3[] points = new Vector3[MainRoadNodes.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector3(MainRoadNodes[i].x, Height(MainRoadNodes[i].x, MainRoadNodes[i].y) + RoadPointLift, MainRoadNodes[i].y);
            GameObject road = new GameObject("Bagan laterite road • temple plain"); road.transform.SetParent(root, false);
            Mesh mesh = MakeRibbon(points, RoadHalfWidth * 2f, RoadRibbonLift);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            road.AddComponent<MeshRenderer>().sharedMaterial = CreateRoadMaterial();
            road.AddComponent<MeshCollider>().sharedMesh = mesh;

            // The village road is a modest-width walking and local traffic lane. Keep
            // it visually separate from the private house yard beside the road.
            Vector3[] villageLane = new Vector3[VistaRoadNodes.Length];
            for (int i = 0; i < villageLane.Length; i++)
                villageLane[i] = new Vector3(VistaRoadNodes[i].x, Height(VistaRoadNodes[i].x, VistaRoadNodes[i].y), VistaRoadNodes[i].y);
            GameObject laneShoulder = new GameObject("Sunset village lane • sandy shoulders");
            laneShoulder.transform.SetParent(root, false);
            laneShoulder.AddComponent<MeshFilter>().sharedMesh = MakeRibbon(villageLane, 6.4f, 0.015f);
            Material shoulder = RuntimeMaterial.Create(Color.white, 0.02f);
            shoulder.mainTexture = dryFieldTexture != null ? dryFieldTexture : lateriteTexture;
            if (shoulder.mainTexture != null) shoulder.mainTextureScale = new Vector2(1.0f, 2.2f);
            laneShoulder.AddComponent<MeshRenderer>().sharedMaterial = shoulder;
            GameObject lane = new GameObject("Sunset village lane • winding laterite track");
            lane.transform.SetParent(root, false);
            lane.AddComponent<MeshFilter>().sharedMesh = MakeRibbon(villageLane, 4.2f, 0.055f);
            lane.AddComponent<MeshRenderer>().sharedMaterial = CreateRoadMaterial();
            lane.AddComponent<MeshCollider>().sharedMesh = lane.GetComponent<MeshFilter>().sharedMesh;
        }

        private static Mesh MakeRibbon(Vector3[] points, float width, float yLift)
        {
            Vector3[] vertices = new Vector3[points.Length * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[(points.Length - 1) * 6];
            float distance = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 direction = i == 0 ? points[1] - points[0] : i == points.Length - 1 ? points[i] - points[i - 1] : points[i + 1] - points[i - 1];
                Vector3 side = Vector3.Cross(direction.normalized, Vector3.up).normalized * width * 0.5f;
                Vector3 center = points[i] + Vector3.up * yLift;
                vertices[i * 2] = center - side; vertices[i * 2 + 1] = center + side;
                if (i > 0) distance += Vector3.Distance(points[i], points[i - 1]);
                uv[i * 2] = new Vector2(0f, distance / 5f); uv[i * 2 + 1] = new Vector2(1f, distance / 5f);
                if (i < points.Length - 1)
                {
                    int a = i * 2; int k = i * 6;
                    triangles[k] = a; triangles[k + 1] = a + 1; triangles[k + 2] = a + 2;
                    triangles[k + 3] = a + 1; triangles[k + 4] = a + 3; triangles[k + 5] = a + 2;
                }
            }
            Mesh mesh = new Mesh { name = "Path mesh" }; mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals();
            return mesh;
        }

        private static void CreateVillage(Transform root, GameBootstrap game)
        {
            Vector3[] houseSpots = { new Vector3(-19f, 0f, 4f), new Vector3(22f, 0f, 13f), new Vector3(14f, 0f, -28f) };
            for (int i = 0; i < houseSpots.Length; i++) houseSpots[i].y = Height(houseSpots[i].x, houseSpots[i].z);
            CreateHouse(root, "Nyaung U Bazaar", houseSpots[0], 0, "market", "Bazaar counter");
            CreateHouse(root, "Ayeyarwady Teahouse", houseSpots[1], 1, "cafe", "Order tea and coffee");
            CreateHouse(root, "Bagan Timber Residence", houseSpots[2], 2, null, null);
            CreateWell(root, new Vector3(0f, Height(0f, 0f), 12f));
            CreateLamp(root, new Vector3(-8f, Height(-8f, -12f), -12f));
            CreateLamp(root, new Vector3(8f, Height(8f, -12f), -12f));

            GameObject guide = new GameObject("Mara • Nyaung U guide"); guide.transform.SetParent(root, false);
            guide.transform.position = new Vector3(2f, Height(2f, -2f), -2f);
            PlayerAvatarFactory.Build(guide.transform, 1, 2, 3, true);
            CapsuleCollider guideCollider = guide.AddComponent<CapsuleCollider>();
            guideCollider.center = new Vector3(0f, 1.05f, 0f); guideCollider.height = 2.25f; guideCollider.radius = 0.48f; guideCollider.isTrigger = true;
            WorldInteractable npc = guide.AddComponent<WorldInteractable>();
            npc.kind = WorldInteractable.InteractionKind.Guide;
            npc.title = "Mara, Nyaung U guide";
            npc.description = "The Ayeyarwady banks are full of moonleaf after the rains. Gather three sprigs and I’ll show you the old road through the Bagan temple plain.";
        }

        /// <summary>Builds the close village framing and roadside details from the Bagan sunset reference.</summary>
        private static void CreateReferenceVista(Transform root)
        {
            // A large walk-in brick pagoda sits just beyond the bend, with its open
            // doorway facing back toward the player’s starting view.
            // Keep the hero temple in the opening camera view and close to the
            // village road, like the near-left pagoda in the supplied reference.
            Vector3 templePosition = new Vector3(-12f, Height(-12f, 22f), 22f);
            CreateWalkInShrine(root, templePosition, "Sunset road pagoda • open Buddha sanctuary");
            GameObject heroTemple = root.Find("Sunset road pagoda • open Buddha sanctuary • Walk-in pagoda").gameObject;
            heroTemple.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            heroTemple.transform.localScale = Vector3.one * 1.38f;
            CreateAccessiblePagodaApproach(root, templePosition);

            // The right side of the scene has a Myanmar teak house lifted above the
            // fields, with a stair, veranda, baskets, and a steep thatch roof.
            Vector3 stiltHousePosition = new Vector3(29f, Height(29f, 17f), 17f);
            CreateStiltHouse(root, stiltHousePosition);
            CreateStiltHouseCourtyard(root, stiltHousePosition);
            CreateMarketStall(root, new Vector3(20f, Height(20f, 4f), 4f), "Roadside fruit stall", new Color(0.70f, 0.30f, 0.13f));
            CreateMarketStall(root, new Vector3(51f, Height(51f, 34f), 34f), "Village tea stall", new Color(0.66f, 0.40f, 0.20f));
            CreateRiceFields(root);

            // A broad tamarind canopy frames the left edge; palms and smaller shade
            // trees frame the right without blocking the road or shrine entrance.
            CreateVistaTree(root, "Large framing tamarind • left", -31f, 11f, 2.8f, false);
            CreateVistaTree(root, "Tamarind grove • pagoda side", -42f, 48f, 2.2f, false);
            CreateVistaTree(root, "Sugar palm • village edge", 52f, 18f, 2.6f, true);
            CreateVistaTree(root, "Sugar palm • fields", 60f, 48f, 2.3f, true);
            CreateVistaTree(root, "Tamarind • village lane", 39f, 2f, 1.7f, false);
        }

        private static void CreateAccessiblePagodaApproach(Transform root, Vector3 templePosition)
        {
            // A continuous stone walkway leads from the village lane to the open
            // front arch, making the large nearby pagoda easy to find on foot.
            Vector3[] points = {
                new Vector3(1f, GroundHeight(1f, -8f) + 0.02f, -8f),
                new Vector3(-3.5f, GroundHeight(-3.5f, -4f) + 0.02f, -4f),
                new Vector3(-6.5f, GroundHeight(-6.5f, 0f) + 0.02f, 0f),
                new Vector3(-9.5f, GroundHeight(-9.5f, 4.5f) + 0.02f, 4.5f),
                new Vector3(templePosition.x, GroundHeight(templePosition.x, 9.8f) + 0.02f, 9.8f)
            };
            GameObject path = new GameObject("Walkable laterite and sandstone path to the 3D pagoda");
            path.transform.SetParent(root, false);
            Mesh mesh = MakeRibbon(points, 3.7f, 0.075f);
            path.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material stone = RuntimeMaterial.Create(Color.white, 0.04f);
            stone.mainTexture = lateriteTexture != null ? lateriteTexture : templeBrickTexture;
            stone.mainTextureScale = new Vector2(1.0f, 2.5f);
            path.AddComponent<MeshRenderer>().sharedMaterial = stone;
            path.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Low edge stones define the route without fencing off the surrounding
            // ground, so the player can still explore freely around the sanctuary.
            Color sandstone = new Color(0.72f, 0.52f, 0.33f);
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 direction = points[i] - points[i - 1];
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.001f) continue;
                direction.Normalize();
                Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;
                Vector3 center = points[i] + Vector3.up * 0.08f;
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    GameObject border = Primitive(root, "Pagoda walkway sandstone edging", PrimitiveType.Cube,
                        center + side * (edge * 2.0f), new Vector3(0.38f, 0.16f, 1.15f), sandstone, false);
                    border.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
                }
            }
        }

        private static void CreateVistaTree(Transform root, string name, float x, float z, float scale, bool palm)
        {
            GameObject tree = CreateTreeObject(root, palm);
            tree.name = name;
            tree.transform.position = new Vector3(x, Height(x, z), z);
            tree.transform.localScale = new Vector3(scale, scale, scale);
            tree.transform.rotation = Quaternion.Euler(0f, (x * 13f + z * 7f) % 360f, 0f);
        }

        private static void CreateStiltHouse(Transform root, Vector3 position)
        {
            GameObject house = new GameObject("Raised teak village house • stilt veranda");
            house.transform.SetParent(root, false);
            house.transform.position = position;
            Color teak = new Color(0.24f, 0.13f, 0.075f);
            Color wall = new Color(0.56f, 0.37f, 0.23f);
            Color thatch = new Color(0.30f, 0.20f, 0.12f);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Primitive(house.transform, "Tall teak stilt", PrimitiveType.Cylinder,
                    new Vector3(x * 3.0f, 1.45f, z * 2.8f), new Vector3(0.20f, 1.55f, 0.20f), teak, true);
            Primitive(house.transform, "Raised timber floor", PrimitiveType.Cube,
                new Vector3(0f, 3.05f, 0f), new Vector3(7.5f, 0.32f, 7.0f), new Color(0.40f, 0.27f, 0.16f), true);
            Primitive(house.transform, "Back woven wall", PrimitiveType.Cube,
                new Vector3(0f, 5.15f, -3.30f), new Vector3(7.0f, 3.8f, 0.18f), wall, true);
            Primitive(house.transform, "Left woven wall", PrimitiveType.Cube,
                new Vector3(-3.40f, 5.15f, -0.25f), new Vector3(0.18f, 3.8f, 6.0f), wall, true);
            Primitive(house.transform, "Right woven wall", PrimitiveType.Cube,
                new Vector3(3.40f, 5.15f, -0.25f), new Vector3(0.18f, 3.8f, 6.0f), wall, true);
            Primitive(house.transform, "Open veranda rail", PrimitiveType.Cube,
                new Vector3(0f, 4.15f, 3.0f), new Vector3(6.5f, 0.16f, 0.14f), teak, false);
            GameObject roofLeft = Primitive(house.transform, "Thatch roof • left slope", PrimitiveType.Cube,
                new Vector3(-1.85f, 7.45f, -0.15f), new Vector3(4.6f, 0.36f, 8.0f), thatch, true);
            roofLeft.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
            GameObject roofRight = Primitive(house.transform, "Thatch roof • right slope", PrimitiveType.Cube,
                new Vector3(1.85f, 7.45f, -0.15f), new Vector3(4.6f, 0.36f, 8.0f), thatch, true);
            roofRight.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            Primitive(house.transform, "Teak roof ridge", PrimitiveType.Cylinder,
                new Vector3(0f, 8.58f, -0.15f), new Vector3(0.17f, 4.1f, 0.17f), teak, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Primitive(house.transform, "Ladder stair foot", PrimitiveType.Cube,
                new Vector3(0f, 0.16f, 5.0f), new Vector3(1.6f, 0.28f, 2.4f), new Color(0.40f, 0.27f, 0.16f), true);
            for (int step = 0; step < 5; step++)
                Primitive(house.transform, "Timber stair tread", PrimitiveType.Cube,
                    new Vector3(0f, 0.42f + step * 0.42f, 5.4f - step * 0.43f), new Vector3(1.75f, 0.14f, 0.42f), teak, true);
            Primitive(house.transform, "Clay storage jar", PrimitiveType.Cylinder,
                new Vector3(2.55f, 3.70f, 2.0f), new Vector3(0.48f, 0.68f, 0.48f), new Color(0.54f, 0.27f, 0.15f), false);
            Primitive(house.transform, "Veranda woven basket", PrimitiveType.Cylinder,
                new Vector3(-2.2f, 3.55f, 2.3f), new Vector3(0.52f, 0.48f, 0.52f), new Color(0.62f, 0.43f, 0.22f), false);
        }

        private static void CreateStiltHouseCourtyard(Transform root, Vector3 housePosition)
        {
            const float halfWidth = 7.5f;
            const float halfDepth = 8.5f;
            float centerX = housePosition.x;
            float centerZ = housePosition.z + 4f;
            float baseHeight = Height(centerX, centerZ);
            GameObject yard = new GameObject("Raised teak house • private earth courtyard");
            yard.transform.SetParent(root, false);
            yard.transform.position = new Vector3(centerX, baseHeight, centerZ);

            const int subdivisions = 6;
            Vector3[] vertices = new Vector3[(subdivisions + 1) * (subdivisions + 1)];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[subdivisions * subdivisions * 6];
            int triangle = 0;
            for (int z = 0; z <= subdivisions; z++)
            for (int x = 0; x <= subdivisions; x++)
            {
                float localX = Mathf.Lerp(-halfWidth, halfWidth, x / (float)subdivisions);
                float localZ = Mathf.Lerp(-halfDepth, halfDepth, z / (float)subdivisions);
                int index = z * (subdivisions + 1) + x;
                vertices[index] = new Vector3(localX,
                    Height(centerX + localX, centerZ + localZ) - baseHeight + 0.035f, localZ);
                uv[index] = new Vector2(x / (float)subdivisions * 3f, z / (float)subdivisions * 3f);
                if (x >= subdivisions || z >= subdivisions) continue;
                int nextRow = index + subdivisions + 1;
                triangles[triangle++] = index;
                triangles[triangle++] = nextRow;
                triangles[triangle++] = index + 1;
                triangles[triangle++] = index + 1;
                triangles[triangle++] = nextRow;
                triangles[triangle++] = nextRow + 1;
            }

            Mesh yardMesh = new Mesh { name = "Separate packed-earth house yard" };
            yardMesh.vertices = vertices;
            yardMesh.uv = uv;
            yardMesh.triangles = triangles;
            yardMesh.RecalculateNormals();
            yard.AddComponent<MeshFilter>().sharedMesh = yardMesh;
            Material yardMaterial = RuntimeMaterial.Create(new Color(0.52f, 0.42f, 0.28f), 0.04f);
            yard.AddComponent<MeshRenderer>().sharedMaterial = yardMaterial;

            Color timber = new Color(0.30f, 0.20f, 0.12f);
            float west = centerX - halfWidth;
            float east = centerX + halfWidth;
            float south = centerZ - halfDepth;
            float north = centerZ + halfDepth;
            float gateStart = centerZ - 2.5f;
            float gateEnd = centerZ + 2.5f;
            CreateCourtyardFenceRun(root, new Vector3(west, 0f, south), new Vector3(west, 0f, gateStart), timber);
            CreateCourtyardFenceRun(root, new Vector3(west, 0f, gateEnd), new Vector3(west, 0f, north), timber);
            CreateCourtyardFenceRun(root, new Vector3(east, 0f, south), new Vector3(east, 0f, north), timber);
            CreateCourtyardFenceRun(root, new Vector3(west, 0f, south), new Vector3(east, 0f, south), timber);
            CreateCourtyardFenceRun(root, new Vector3(west, 0f, north), new Vector3(east, 0f, north), timber);

            Vector3[] yardApproach = {
                new Vector3(18f, Height(18f, 13f), 13f),
                new Vector3(west, Height(west, centerZ), centerZ),
                new Vector3(west + 4f, Height(west + 4f, centerZ), centerZ)
            };
            GameObject path = new GameObject("Short footpath • village road to house gate");
            path.transform.SetParent(root, false);
            path.AddComponent<MeshFilter>().sharedMesh = MakeRibbon(yardApproach, 2.3f, 0.055f);
            path.AddComponent<MeshRenderer>().sharedMaterial = RuntimeMaterial.Create(new Color(0.62f, 0.48f, 0.30f), 0.05f);
        }

        private static void CreateCourtyardFenceRun(Transform root, Vector3 start, Vector3 end, Color timber)
        {
            Vector2 startPoint = new Vector2(start.x, start.z);
            Vector2 endPoint = new Vector2(end.x, end.z);
            float length = Vector2.Distance(startPoint, endPoint);
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 2.2f));
            Vector3[] posts = new Vector3[count + 1];
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 point = Vector3.Lerp(start, end, t);
                point.y = Height(point.x, point.z);
                posts[i] = point;
                Primitive(root, "Courtyard fence post", PrimitiveType.Cylinder,
                    point + Vector3.up * 0.56f, new Vector3(0.10f, 0.56f, 0.10f), timber, true);
            }

            for (int i = 0; i < count; i++)
            {
                Vector3 direction = posts[i + 1] - posts[i];
                Vector3 center = (posts[i] + posts[i + 1]) * 0.5f;
                for (int rail = 0; rail < 2; rail++)
                {
                    GameObject beam = Primitive(root, "Low courtyard fence rail", PrimitiveType.Cube,
                        center + Vector3.up * (0.38f + rail * 0.40f),
                        new Vector3(direction.magnitude + 0.08f, 0.10f, 0.10f), timber, true);
                    beam.transform.rotation = Quaternion.AngleAxis(Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg, Vector3.up);
                }
            }
        }

        private static void CreateMarketStall(Transform root, Vector3 position, string name, Color awning)
        {
            GameObject stall = new GameObject(name);
            stall.transform.SetParent(root, false);
            stall.transform.position = position;
            Color timber = new Color(0.32f, 0.20f, 0.12f);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Primitive(stall.transform, "Bamboo stall post", PrimitiveType.Cylinder,
                    new Vector3(x * 2.25f, 1.45f, z * 1.65f), new Vector3(0.09f, 1.45f, 0.09f), timber, true);
            Primitive(stall.transform, "Fruit stall canopy", PrimitiveType.Cube,
                new Vector3(0f, 2.95f, 0f), new Vector3(5.2f, 0.18f, 4.0f), awning, false);
            Primitive(stall.transform, "Market counter", PrimitiveType.Cube,
                new Vector3(0f, 0.85f, 1.05f), new Vector3(4.1f, 0.95f, 0.75f), timber, true);
            Color[] produce = { new Color(0.80f, 0.55f, 0.13f), new Color(0.48f, 0.55f, 0.16f), new Color(0.72f, 0.24f, 0.12f) };
            for (int i = 0; i < 6; i++)
                Primitive(stall.transform, "Basket of market produce", PrimitiveType.Sphere,
                    new Vector3(-1.5f + (i % 3) * 1.5f, 1.48f, 1.0f + (i / 3) * 0.27f),
                    new Vector3(0.55f, 0.28f, 0.44f), produce[i % produce.Length], false);
        }

        private static void CreateRiceFields(Transform root)
        {
            Color soil = new Color(0.36f, 0.30f, 0.18f);
            Color green = new Color(0.31f, 0.43f, 0.18f);
            Vector3[] plots = {
                new Vector3(75f, 0f, -4f), new Vector3(88f, 0f, 23f), new Vector3(75f, 0f, 49f)
            };
            for (int field = 0; field < plots.Length; field++)
            {
                Vector3 p = plots[field]; p.y = Height(p.x, p.z) + 0.025f;
                Primitive(root, "Bagan village rice field • raised earth bank", PrimitiveType.Cube,
                    p, new Vector3(25f, 0.13f, 16f), soil, false);
                for (int row = 0; row < 7; row++)
                {
                    Primitive(root, "Rice crop row", PrimitiveType.Cube,
                        new Vector3(p.x - 10.5f + row * 3.5f, p.y + 0.16f, p.z),
                        new Vector3(0.55f, 0.22f, 14.5f), green, false);
                }
            }
        }

        private static void CreateMountainBackdrops(Transform root)
        {
            CreateMountainRidge(root, "Lavender Shan foothill ridge", 298f, 0.0f, 0.72f, new Color(0.42f, 0.34f, 0.34f));
            CreateMountainRidge(root, "Far blue Shan mountain ridge", 326f, 17f, 1.0f, new Color(0.31f, 0.34f, 0.38f));
        }

        private static void CreateMountainRidge(Transform root, string name, float depth, float heightOffset, float scale, Color color)
        {
            const int sections = 65;
            Vector3[] vertices = new Vector3[sections * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[(sections - 1) * 6];
            System.Random random = new System.Random((int)depth * 41);
            for (int i = 0; i < sections; i++)
            {
                float x = Mathf.Lerp(-WorldEdge, WorldEdge, i / (float)(sections - 1));
                float broad = Mathf.PerlinNoise(i * 0.075f + depth, 0.68f);
                float peak = 7f + broad * 21f + (float)random.NextDouble() * 7f;
                vertices[i * 2] = new Vector3(x, -1f + heightOffset, depth);
                vertices[i * 2 + 1] = new Vector3(x, -1f + heightOffset + peak * scale, depth);
                uv[i * 2] = new Vector2(i / 8f, 0f); uv[i * 2 + 1] = new Vector2(i / 8f, 1f);
                if (i < sections - 1)
                {
                    int t = i * 6, v = i * 2;
                    triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
                }
            }
            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals();
            GameObject ridge = new GameObject(name);
            ridge.transform.SetParent(root, false);
            ridge.AddComponent<MeshFilter>().sharedMesh = mesh;
            ridge.AddComponent<MeshRenderer>().sharedMaterial = RuntimeMaterial.Create(color, 0f);
        }

        private static void CreateDistantTempleSkyline(Transform root)
        {
            // A wider arc of small brick spires reads as the thousands of temples
            // visible across the real Bagan plain and stays beyond the road route.
            Vector2[] skyline = {
                new Vector2(-190f, 225f), new Vector2(-160f, 177f), new Vector2(-124f, 246f),
                new Vector2(-91f, 154f), new Vector2(-57f, 219f), new Vector2(-22f, 166f),
                new Vector2(17f, 246f), new Vector2(53f, 183f), new Vector2(86f, 228f),
                new Vector2(123f, 159f), new Vector2(158f, 240f), new Vector2(190f, 193f)
            };
            for (int i = 0; i < skyline.Length; i++)
            {
                float size = 4.8f + (i % 4) * 0.8f;
                float x = skyline[i].x, z = skyline[i].y;
                CreatePagoda(root, "Distant Bagan temple skyline " + (i + 1),
                    new Vector3(x, Height(x, z), z), size, new Color(0.55f, 0.34f, 0.27f), i == 6 || i == 10);
            }
        }

        private static void CreateSunsetClouds(Transform root)
        {
            Color[] shades = { new Color(0.92f, 0.63f, 0.51f), new Color(0.72f, 0.56f, 0.58f), new Color(0.98f, 0.74f, 0.52f) };
            Vector3[] clouds = {
                new Vector3(-115f, 73f, 155f), new Vector3(-64f, 82f, 210f), new Vector3(-10f, 70f, 180f),
                new Vector3(45f, 84f, 220f), new Vector3(109f, 72f, 173f), new Vector3(164f, 88f, 212f),
                new Vector3(-193f, 68f, 242f), new Vector3(204f, 76f, 260f)
            };
            for (int i = 0; i < clouds.Length; i++)
            {
                GameObject cloud = new GameObject("Sunset cloud bank " + (i + 1));
                cloud.transform.SetParent(root, false);
                cloud.transform.position = clouds[i];
                for (int puff = 0; puff < 4; puff++)
                {
                    Vector3 offset = new Vector3((puff - 1.5f) * 4.5f, (puff % 2) * 1.2f, (puff % 2) * 0.65f);
                    Primitive(cloud.transform, "Rose gold cloud", PrimitiveType.Sphere,
                        offset, new Vector3(6.8f, 1.8f + (puff % 2), 3.5f), shades[(i + puff) % shades.Length], false);
                }
            }
        }

        private static void CreateHouse(Transform parent, string name, Vector3 position, int variant, string shopId, string shopPrompt)
        {
            GameObject house = new GameObject(name); house.transform.SetParent(parent, false); house.transform.position = position;
            Color[] walls = { new Color(0.72f,0.55f,0.34f), new Color(0.64f,0.48f,0.30f), new Color(0.77f,0.65f,0.43f) };
            Color wallColor = walls[variant % walls.Length];
            Color teak = new Color(0.27f,0.15f,0.085f);
            Color roofColor = variant == 1 ? new Color(0.31f,0.20f,0.12f) : new Color(0.24f,0.14f,0.085f);
            // Timber posts, ochre infill, and layered pyatthat-style eaves give the
            // usable bazaar and teahouse a Myanmar village silhouette.
            Primitive(house.transform, "Teak floor", PrimitiveType.Cube, new Vector3(0f,-0.03f,0f), new Vector3(12f,0.06f,9f), new Color(0.36f,0.24f,0.14f), true);
            Primitive(house.transform, "Back wall", PrimitiveType.Cube, new Vector3(0f,3.05f,-4.42f), new Vector3(12f,6f,0.18f), wallColor, true);
            Primitive(house.transform, "Left wall", PrimitiveType.Cube, new Vector3(-5.92f,3.05f,0f), new Vector3(0.18f,6f,9f), wallColor, true);
            Primitive(house.transform, "Right wall", PrimitiveType.Cube, new Vector3(5.92f,3.05f,0f), new Vector3(0.18f,6f,9f), wallColor, true);
            Primitive(house.transform, "Front left wall", PrimitiveType.Cube, new Vector3(-4.05f,3.05f,4.42f), new Vector3(3.9f,6f,0.18f), wallColor, true);
            Primitive(house.transform, "Front right wall", PrimitiveType.Cube, new Vector3(4.05f,3.05f,4.42f), new Vector3(3.9f,6f,0.18f), wallColor, true);
            Primitive(house.transform, "Front lintel", PrimitiveType.Cube, new Vector3(0f,5.45f,4.42f), new Vector3(4.2f,1.2f,0.18f), wallColor, true);
            Primitive(house.transform, "Lower pyatthat roof • front", PrimitiveType.Cube, new Vector3(0f,6.55f,-2.25f), new Vector3(14f,0.55f,5.3f), roofColor, true).transform.localRotation = Quaternion.Euler(-29f,0f,0f);
            Primitive(house.transform, "Lower pyatthat roof • back", PrimitiveType.Cube, new Vector3(0f,6.55f,2.25f), new Vector3(14f,0.55f,5.3f), roofColor, true).transform.localRotation = Quaternion.Euler(29f,0f,0f);
            Primitive(house.transform, "Upper pyatthat roof • front", PrimitiveType.Cube, new Vector3(0f,7.75f,-1.25f), new Vector3(8.3f,0.34f,3.1f), roofColor, false).transform.localRotation = Quaternion.Euler(-27f,0f,0f);
            Primitive(house.transform, "Upper pyatthat roof • back", PrimitiveType.Cube, new Vector3(0f,7.75f,1.25f), new Vector3(8.3f,0.34f,3.1f), roofColor, false).transform.localRotation = Quaternion.Euler(27f,0f,0f);
            Primitive(house.transform, "Teak ridge beam", PrimitiveType.Cube, new Vector3(0f,8.4f,0f), new Vector3(0.24f,0.24f,2.8f), teak, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(house.transform, "Carved teak corner post", PrimitiveType.Cylinder, new Vector3(side * 5.45f,1.6f,4.75f), new Vector3(0.16f,1.75f,0.16f), teak, true);
                Primitive(house.transform, "Carved teak corner post", PrimitiveType.Cylinder, new Vector3(side * 5.45f,1.6f,-4.35f), new Vector3(0.16f,1.75f,0.16f), teak, true);
                Primitive(house.transform, "Front veranda post", PrimitiveType.Cylinder, new Vector3(side * 4.7f,1.55f,5.25f), new Vector3(0.13f,1.65f,0.13f), teak, true);
            }
            Primitive(house.transform, "Veranda beam", PrimitiveType.Cube, new Vector3(0f,3.15f,5.23f), new Vector3(10f,0.18f,0.18f), teak, false);
            Primitive(house.transform, "Veranda shade", PrimitiveType.Cube, new Vector3(0f,3.45f,5.05f), new Vector3(11f,0.22f,2f), roofColor, true);
            GameObject hinge = new GameObject("Door hinge"); hinge.transform.SetParent(house.transform,false); hinge.transform.localPosition = new Vector3(-1.1f,0f,4.42f);
            GameObject door = Primitive(hinge.transform,"Carved teak door",PrimitiveType.Cube,new Vector3(1.1f,1.4f,0f),new Vector3(2.15f,2.8f,0.18f),teak,true);
            DoorToggle toggle = hinge.AddComponent<DoorToggle>(); toggle.doorPanel = door.transform; toggle.doorBlocker = door.GetComponent<Collider>();
            SphereCollider prompt = hinge.AddComponent<SphereCollider>(); prompt.isTrigger = true; prompt.radius = 1.65f;
            WorldInteractable doorAction = hinge.AddComponent<WorldInteractable>(); doorAction.kind = WorldInteractable.InteractionKind.Door; doorAction.title = "Timber house door";
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(house.transform,"Lattice window",PrimitiveType.Cube,new Vector3(side*4f,3.35f,4.62f),new Vector3(1.6f,1.55f,0.12f),new Color(0.22f,0.27f,0.22f),false);
                Primitive(house.transform,"Window teak lintel",PrimitiveType.Cube,new Vector3(side*4f,4.18f,4.70f),new Vector3(1.82f,0.14f,0.10f),teak,false);
                Primitive(house.transform,"Window teak sill",PrimitiveType.Cube,new Vector3(side*4f,2.52f,4.70f),new Vector3(1.82f,0.14f,0.10f),teak,false);
                Primitive(house.transform,"Window lattice",PrimitiveType.Cube,new Vector3(side*4f,3.35f,4.70f),new Vector3(0.11f,1.55f,0.1f),teak,false);
            }
            Primitive(house.transform,"Teak bazaar counter",PrimitiveType.Cube,new Vector3(3.6f,0.72f,-1.1f),new Vector3(2.7f,1.25f,0.8f),new Color(0.36f,0.21f,0.11f),true);
            Primitive(house.transform,"Low tea table",PrimitiveType.Cube,new Vector3(-2.7f,0.58f,0.4f),new Vector3(2.1f,0.16f,1.2f),new Color(0.42f,0.28f,0.16f),true);
            Primitive(house.transform,"Timber shelf",PrimitiveType.Cube,new Vector3(0f,1.25f,-4.12f),new Vector3(3.7f,2.1f,0.38f),teak,true);
            Primitive(house.transform,"Bed",PrimitiveType.Cube,new Vector3(-3.7f,0.55f,-2.9f),new Vector3(2.8f,0.5f,1.7f),new Color(0.53f,0.49f,0.38f),true);
            GameObject lamp = new GameObject("Interior lantern"); lamp.transform.SetParent(house.transform,false); lamp.transform.localPosition = new Vector3(0f,4.6f,0f);
            Light interiorLight = lamp.AddComponent<Light>(); interiorLight.type=LightType.Point; interiorLight.color=new Color(1f,0.75f,0.48f); interiorLight.intensity=0.85f; interiorLight.range=11f;
            if (!string.IsNullOrEmpty(shopId))
            {
                GameObject counterAction = new GameObject(shopPrompt); counterAction.transform.SetParent(house.transform,false); counterAction.transform.localPosition = new Vector3(3.1f,0.7f,-0.35f);
                SphereCollider shopRange = counterAction.AddComponent<SphereCollider>(); shopRange.isTrigger=true; shopRange.radius=1.8f;
                WorldInteractable shop = counterAction.AddComponent<WorldInteractable>(); shop.kind=WorldInteractable.InteractionKind.Shop; shop.locationId=shopId; shop.title=shopPrompt;
            }
        }

        private static void CreateWell(Transform parent, Vector3 position)
        {
            GameObject root = new GameObject("Village well"); root.transform.SetParent(parent, false); root.transform.position = position;
            Primitive(root.transform, "Stone rim", PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(1.4f, 0.65f, 1.4f), new Color(0.48f,0.47f,0.42f), true);
            Primitive(root.transform, "Water", PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0f), new Vector3(0.9f, 0.06f, 0.9f), new Color(0.12f,0.41f,0.49f), false);
            Primitive(root.transform, "Well post", PrimitiveType.Cube, new Vector3(-1.1f, 1.9f, 0f), new Vector3(0.17f, 2.8f, 0.17f), new Color(0.32f,0.22f,0.14f), false);
            Primitive(root.transform, "Well post", PrimitiveType.Cube, new Vector3(1.1f, 1.9f, 0f), new Vector3(0.17f, 2.8f, 0.17f), new Color(0.32f,0.22f,0.14f), false);
            Primitive(root.transform, "Well beam", PrimitiveType.Cube, new Vector3(0f, 3.25f, 0f), new Vector3(2.5f, 0.15f, 0.18f), new Color(0.32f,0.22f,0.14f), false);
        }

        private static void CreateLamp(Transform parent, Vector3 position)
        {
            GameObject lamp = new GameObject("Village lantern"); lamp.transform.SetParent(parent, false); lamp.transform.position = position;
            Primitive(lamp.transform, "Wood post", PrimitiveType.Cylinder, new Vector3(0f, 1.35f, 0f), new Vector3(0.12f, 1.35f, 0.12f), new Color(0.32f,0.22f,0.14f), true);
            GameObject orb = Primitive(lamp.transform, "Warm lantern", PrimitiveType.Sphere, new Vector3(0f, 2.9f, 0f), new Vector3(0.42f,0.52f,0.42f), new Color(1f,0.69f,0.29f), false);
            Light light = orb.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.68f, 0.35f); light.intensity = 1.7f; light.range = 12f;
        }

        private static void ScatterTrees(Transform root)
        {
            System.Random random = new System.Random(1707);
            // Bagan is a dry plain with scattered shade trees and palms rather than a dense forest.
            for (int i = 0; i < 128; i++)
            {
                float x = (float)(random.NextDouble() * 510.0 - 255.0);
                float z = (float)(random.NextDouble() * 510.0 - 255.0);
                if (x * x + z * z < 64f * 64f || Mathf.Abs(x) > 248f || Mathf.Abs(z) > 248f) continue;
                if (Mathf.Abs(RiverCenterX(z) - x) < 19f) continue;
                if (DistanceToRoad(new Vector2(x, z)) < 7f || DistanceToPolyline(new Vector2(x, z), VistaRoadNodes) < 8f) continue;
                GameObject tree = CreateTreeObject(root, i % 3 == 0);
                tree.transform.position = new Vector3(x, Height(x, z), z);
                float scale = (float)(0.72 + random.NextDouble() * 0.88);
                tree.transform.localScale = new Vector3(scale, scale * (float)(0.9 + random.NextDouble() * 0.35), scale);
                tree.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            }

            // Add greener groves between the village and the distant temple plain.
            for (int i = 0; i < 92; i++)
            {
                float x = (float)(random.NextDouble() * 250.0 - 125.0);
                float z = (float)(random.NextDouble() * 180.0 + 35.0);
                Vector2 point = new Vector2(x, z);
                if (Mathf.Abs(RiverCenterX(z) - x) < 28f || DistanceToRoad(point) < 9f || DistanceToPolyline(point, VistaRoadNodes) < 10f) continue;
                GameObject tree = CreateTreeObject(root, i % 4 == 0);
                tree.transform.position = new Vector3(x, Height(x, z), z);
                float scale = (float)(0.85 + random.NextDouble() * 0.82);
                tree.transform.localScale = new Vector3(scale, scale * (float)(0.92 + random.NextDouble() * 0.25), scale);
                tree.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            }
        }

        private static GameObject CreateTreeObject(Transform parent, bool palm)
        {
            GameObject tree = new GameObject(palm ? "Sugar palm" : "Dry-zone tamarind"); tree.transform.SetParent(parent, false);
            Texture2D foliageTexture = palm ? sugarPalmTexture : tamarindTexture;
            if (foliageTexture != null)
            {
                CreatePhotoTree(tree.transform, foliageTexture, palm);
                return tree;
            }
            Color bark = new Color(0.31f,0.21f,0.13f);
            Color leaf = palm ? new Color(0.38f,0.43f,0.20f) : new Color(0.40f,0.40f,0.20f);
            if (palm)
            {
                Primitive(tree.transform, "Ringed palm trunk", PrimitiveType.Cylinder, new Vector3(0f,3.1f,0f), new Vector3(0.26f,3.2f,0.26f), bark, true);
                Primitive(tree.transform, "Crown", PrimitiveType.Sphere, new Vector3(0f,6.1f,0f), new Vector3(0.65f,0.45f,0.65f), new Color(0.55f,0.43f,0.21f), false);
                for (int i = 0; i < 9; i++)
                {
                    float angle = i * 40f;
                    GameObject frond = Primitive(tree.transform, "Palm frond", PrimitiveType.Sphere, new Vector3(0f,6.0f,0f), new Vector3(0.42f,0.12f,3.1f), leaf, false);
                    frond.transform.localRotation = Quaternion.Euler(20f, angle, -22f);
                }
                return tree;
            }
            Primitive(tree.transform, "Tamarind trunk", PrimitiveType.Cylinder, new Vector3(0f,2.8f,0f), new Vector3(0.36f,2.9f,0.36f), bark, true);
            Primitive(tree.transform, "Canopy branch", PrimitiveType.Cylinder, new Vector3(-0.72f,4.7f,0f), new Vector3(0.16f,1.35f,0.16f), bark, false).transform.localRotation = Quaternion.Euler(0f,0f,48f);
            Primitive(tree.transform, "Canopy branch", PrimitiveType.Cylinder, new Vector3(0.72f,4.8f,0.2f), new Vector3(0.15f,1.35f,0.15f), bark, false).transform.localRotation = Quaternion.Euler(0f,0f,-45f);
            Primitive(tree.transform, "Open shade canopy", PrimitiveType.Sphere, new Vector3(0f,5.4f,0f), new Vector3(4.4f,1.8f,4.0f), leaf, false);
            Primitive(tree.transform, "Canopy cluster", PrimitiveType.Sphere, new Vector3(-1.3f,5.15f,0.3f), new Vector3(2.4f,1.35f,2.0f), Color.Lerp(leaf, new Color(0.68f,0.51f,0.25f), 0.18f), false);
            Primitive(tree.transform, "Canopy cluster", PrimitiveType.Sphere, new Vector3(1.25f,5.25f,-0.4f), new Vector3(2.5f,1.45f,2.2f), Color.Lerp(leaf, Color.white, 0.06f), false);
            return tree;
        }

        private static void CreatePhotoTree(Transform parent, Texture2D texture, bool palm)
        {
            // Crossed alpha textured cards keep the distant grove photographic and
            // inexpensive, while a capsule retains solid collision at the trunk.
            float height = palm ? 8.2f : 6.4f;
            float width = palm ? 4.2f : 7.6f;
            Mesh mesh = new Mesh { name = palm ? "Crossed sugar palm photo cards" : "Crossed tamarind photo cards" };
            Vector3[] vertices = new Vector3[16];
            Vector2[] uv = new Vector2[16];
            int[] triangles = new int[24];
            Vector3[] widths = { Vector3.right * width * 0.5f, Vector3.forward * width * 0.5f };
            for (int plane = 0; plane < 2; plane++)
            {
                int v = plane * 8;
                Vector3 halfWidth = widths[plane];
                vertices[v] = -halfWidth;
                vertices[v + 1] = halfWidth;
                vertices[v + 2] = -halfWidth + Vector3.up * height;
                vertices[v + 3] = halfWidth + Vector3.up * height;
                vertices[v + 4] = vertices[v];
                vertices[v + 5] = vertices[v + 2];
                vertices[v + 6] = vertices[v + 1];
                vertices[v + 7] = vertices[v + 3];
                uv[v] = new Vector2(0f, 0f); uv[v + 1] = new Vector2(1f, 0f);
                uv[v + 2] = new Vector2(0f, 1f); uv[v + 3] = new Vector2(1f, 1f);
                uv[v + 4] = new Vector2(0f, 0f); uv[v + 5] = new Vector2(0f, 1f);
                uv[v + 6] = new Vector2(1f, 0f); uv[v + 7] = new Vector2(1f, 1f);
                int t = plane * 12;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                triangles[t + 6] = v + 4; triangles[t + 7] = v + 6; triangles[t + 8] = v + 5;
                triangles[t + 9] = v + 6; triangles[t + 10] = v + 7; triangles[t + 11] = v + 5;
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            GameObject foliage = new GameObject("Photo-real foliage • crossed cards");
            foliage.transform.SetParent(parent, false);
            foliage.AddComponent<MeshFilter>().sharedMesh = mesh;
            Shader shader = Shader.Find("Unlit/Transparent") ?? Shader.Find("Sprites/Default");
            Material material = new Material(shader) { name = palm ? "Sugar palm photo foliage" : "Tamarind photo foliage" };
            material.mainTexture = texture;
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            foliage.AddComponent<MeshRenderer>().sharedMaterial = material;
            CapsuleCollider trunk = parent.gameObject.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(0f, height * 0.33f, 0f);
            trunk.height = height * 0.70f;
            trunk.radius = palm ? 0.26f : 0.42f;
        }

        private static void ScatterGround(Transform root)
        {
            System.Random random = new System.Random(803);
            for (int i = 0; i < 72; i++)
            {
                float x = (float)(random.NextDouble() * 420.0 - 210.0);
                float z = (float)(random.NextDouble() * 420.0 - 210.0);
                if (x * x + z * z < 50f * 50f || Mathf.Abs(RiverCenterX(z) - x) < 18f) continue;
                Vector3 ground = new Vector3(x, Height(x,z), z);
                if (i % 3 == 0)
                {
                    GameObject scrub = new GameObject("Dry grass and scrub"); scrub.transform.SetParent(root,false); scrub.transform.position = ground;
                    Color dryGrass = new Color(0.62f,0.51f,0.28f);
                    for (int blade = 0; blade < 4; blade++)
                    {
                        float angle = blade * 45f;
                        GameObject stem = Primitive(scrub.transform,"Grass blade",PrimitiveType.Cube,new Vector3(0f,0.28f,0f),new Vector3(0.08f,0.62f,0.08f),dryGrass,false);
                        stem.transform.localRotation = Quaternion.Euler(0f,angle,18f + blade * 3f);
                    }
                }
                else
                {
                    GameObject brick = Primitive(root.transform,"Weathered brick fragment",PrimitiveType.Cube,new Vector3(x,ground.y + 0.12f,z),new Vector3(0.65f + (float)random.NextDouble()*0.75f,0.22f,0.38f + (float)random.NextDouble()*0.5f),new Color(0.53f,0.32f,0.22f),true);
                    brick.transform.rotation = Quaternion.Euler(0f,(float)random.NextDouble()*180f,0f);
                }
            }
        }

        private static void ScatterPickups(Transform root)
        {
            System.Random random = new System.Random(4321);
            for (int i = 0; i < 15; i++)
            {
                float z = (float)(random.NextDouble() * 210.0 - 170.0);
                float bankSide = i % 2 == 0 ? -1f : 1f;
                float x = RiverCenterX(z) + bankSide * (18f + (float)random.NextDouble() * 13f);
                Vector3 position = new Vector3(x, Height(x, z) + 0.15f, z);
                MakePickup(root, "Moonleaf", position, new Color(0.28f,0.75f,0.49f), "herb", "Moonleaf", 1);
            }
            for (int i = 0; i < 12; i++)
            {
                float x = (float)(random.NextDouble() * 340.0 - 170.0);
                float z = (float)(random.NextDouble() * 340.0 - 170.0);
                if (x * x + z * z < 70f * 70f) x += 100f;
                Vector3 position = new Vector3(x, Height(x,z) + 0.65f, z);
                MakePickup(root, "Copper vein", position, new Color(0.70f,0.40f,0.22f), "copper", "Copper ore", 1);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = -45f + i * 12f;
                float z = 28f + ((i % 2) * 8f);
                Vector3 position = new Vector3(x, Height(x,z) + 0.35f, z);
                MakePickup(root, "Wild berry", position, new Color(0.73f,0.22f,0.35f), "berry", "Wild berries", 1);
            }
        }

        private static void MakePickup(Transform parent, string objectName, Vector3 position, Color color, string id, string displayName, int amount)
        {
            GameObject pickup = null;
            if (id == "herb")
            {
                GameObject prefab = Resources.Load<GameObject>("Prefabs/Moonleaf");
                if (prefab != null) pickup = UnityEngine.Object.Instantiate(prefab, parent);
            }
            if (pickup == null)
            {
                pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pickup.transform.SetParent(parent, false);
                pickup.transform.localScale = id == "herb" ? new Vector3(0.65f,0.42f,0.65f) : Vector3.one * 0.75f;
                pickup.GetComponent<Renderer>().sharedMaterial = RuntimeMaterial.Create(color,0.24f);
                SphereCollider collider = pickup.GetComponent<SphereCollider>(); collider.isTrigger = true;
                pickup.AddComponent<WorldInteractable>();
            }
            pickup.name = objectName; pickup.transform.position = position;
            WorldInteractable item = pickup.GetComponent<WorldInteractable>(); item.kind = WorldInteractable.InteractionKind.Pickup;
            item.title = objectName; item.description = "Press E to collect"; item.itemId = id; item.itemName = displayName; item.amount = amount;
        }

        private static void CreateEnemies(Transform root, GameBootstrap game)
        {
            Vector3[] positions = { new Vector3(94f,0f,-220f), new Vector3(124f,0f,-244f), new Vector3(78f,0f,-266f), new Vector3(153f,0f,-207f) };
            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 p = positions[i]; p.y = Height(p.x, p.z);
                GameObject enemy = new GameObject(i == 3 ? "Temple plain scout" : "Plain raider"); enemy.transform.SetParent(root, false); enemy.transform.position = p;
                EnemyAI ai = enemy.AddComponent<EnemyAI>();
                ai.Initialize(game, i == 3 ? "Temple plain scout" : "Plain raider", i == 3 ? new Color(0.48f,0.31f,0.20f) : new Color(0.48f,0.27f,0.20f), i == 3 ? 90 : 60);
                ai.rewardXP = i == 3 ? 55 : 35;
            }
        }

        private static void CreateLandmarks(Transform root)
        {
            CreateWalkInShrine(root, new Vector3(-176f, Height(-176f,144f),144f), "Ananda-inspired Buddha temple");
            CreatePagoda(root, "Dhammayangyi-inspired temple", new Vector3(192f, Height(192f,104f),104f), 21f, new Color(0.60f,0.34f,0.23f), false);
            CreatePagoda(root, "Shwezigon-inspired gilded zedi", new Vector3(-218f, Height(-218f,-88f),-88f), 14f, new Color(0.76f,0.56f,0.25f), true);
            System.Random monuments = new System.Random(2026);
            for (int i = 0; i < 18; i++)
            {
                float angle = i * 2.399f;
                float radius = 85f + (i % 5) * 25f;
                float x = Mathf.Cos(angle) * radius + 15f;
                float z = Mathf.Sin(angle) * radius - 80f;
                if (DistanceToRoad(new Vector2(x,z)) < 9f || Mathf.Abs(RiverCenterX(z)-x) < 24f) continue;
                float size = 4.2f + (float)monuments.NextDouble() * 2.4f;
                CreatePagoda(root, "Bagan brick stupa " + (i + 1), new Vector3(x,Height(x,z),z), size, new Color(0.61f,0.37f,0.25f), false);
            }
            CreateWalkInShrine(root, new Vector3(48f, Height(48f,-46f), -46f), "Nyaung U Buddha hall");
            Vector3 signPos = new Vector3(28f, Height(28f,-42f), -42f);
            GameObject sign = new GameObject("Bagan temple plain marker"); sign.transform.SetParent(root, false); sign.transform.position = signPos;
            Primitive(sign.transform,"Post",PrimitiveType.Cylinder,new Vector3(0f,1.25f,0f),new Vector3(0.13f,1.25f,0.13f),new Color(0.35f,0.25f,0.15f),true);
            Primitive(sign.transform,"Board",PrimitiveType.Cube,new Vector3(0f,2.45f,0f),new Vector3(2.2f,0.75f,0.18f),new Color(0.48f,0.35f,0.21f),true);
            WorldInteractable interactable = sign.AddComponent<WorldInteractable>(); interactable.kind = WorldInteractable.InteractionKind.Sign;
            interactable.title = "Bagan temple plain"; interactable.description = "Follow the old laterite road through brick temples, stupas, palms, and drifting hot-air balloons. The open shrine nearby welcomes visitors. Walk inside and press E at the prayer mat to offer a respectful prayer before the Buddha.";
            GameObject boardTextObject = new GameObject("Temple direction lettering");
            boardTextObject.transform.SetParent(sign.transform, false);
            boardTextObject.transform.localPosition = new Vector3(0f, 2.46f, 0.105f);
            TextMesh boardText = boardTextObject.AddComponent<TextMesh>();
            boardText.text = "BUDDHA HALL\nOPEN TO VISIT";
            boardText.anchor = TextAnchor.MiddleCenter;
            boardText.alignment = TextAlignment.Center;
            boardText.fontSize = 48;
            boardText.characterSize = 0.045f;
            boardText.color = new Color(1f, 0.82f, 0.48f);
            boardText.fontStyle = FontStyle.Bold;
            boardTextObject.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A fully walkable brick vihara with a bright interior and a respectful prayer point.</summary>
        private static void CreateWalkInShrine(Transform parent, Vector3 position, string shrineName)
        {
            GameObject shrine = new GameObject(shrineName + " • Walk-in pagoda");
            shrine.transform.SetParent(parent, false);
            shrine.transform.position = position;

            Color brick = new Color(0.50f, 0.25f, 0.15f);
            Color weatheredBrick = new Color(0.63f, 0.35f, 0.22f);
            Color sandstone = new Color(0.77f, 0.57f, 0.36f);
            Color gold = new Color(0.91f, 0.68f, 0.25f);
            Color darkWood = new Color(0.25f, 0.13f, 0.075f);

            // The front wall has a generous open doorway: the player walks through it,
            // while the side and rear walls keep the room feeling enclosed.
            Primitive(shrine.transform, "Temple sandstone floor", PrimitiveType.Cube,
                new Vector3(0f, 0.02f, 0f), new Vector3(13f, 0.28f, 13f), sandstone, true);
            // A low paved approach makes the open entrance easy to spot and walk through.
            Primitive(shrine.transform, "Sandstone entrance landing", PrimitiveType.Cube,
                new Vector3(0f, 0.08f, 7.30f), new Vector3(4.75f, 0.16f, 1.90f), sandstone, true);
            Primitive(shrine.transform, "Laterite approach path", PrimitiveType.Cube,
                new Vector3(0f, 0.055f, 9.55f), new Vector3(4.35f, 0.11f, 2.75f),
                new Color(0.55f, 0.29f, 0.19f), true);
            // Broad, low brick terraces give the walk-in hall the stepped Bagan
            // silhouette in the reference photos. The center gap lines up with the
            // approach so visitors can still walk straight into the sanctuary.
            CreateOpenFoundationCourse(shrine.transform, "Lower weathered brick terrace", 15.4f, 1.25f,
                0.17f, 0.34f, 2.55f, weatheredBrick, true);
            CreateOpenFoundationCourse(shrine.transform, "Upper temple brick terrace", 14.0f, 1.05f,
                0.44f, 0.24f, 2.45f, brick, true);
            Primitive(shrine.transform, "Front threshold gold inlay", PrimitiveType.Cube,
                new Vector3(0f, 0.18f, 6.40f), new Vector3(3.75f, 0.035f, 0.14f), gold, false);
            Primitive(shrine.transform, "Rear brick wall", PrimitiveType.Cube,
                new Vector3(0f, 3.05f, -6.42f), new Vector3(13f, 6.05f, 0.32f), brick, true);
            Primitive(shrine.transform, "Left brick wall", PrimitiveType.Cube,
                new Vector3(-6.42f, 3.05f, 0f), new Vector3(0.32f, 6.05f, 13f), brick, true);
            Primitive(shrine.transform, "Right brick wall", PrimitiveType.Cube,
                new Vector3(6.42f, 3.05f, 0f), new Vector3(0.32f, 6.05f, 13f), brick, true);
            Primitive(shrine.transform, "Entrance wall left pier", PrimitiveType.Cube,
                new Vector3(-5.0f, 2.65f, 6.42f), new Vector3(2.85f, 5.25f, 0.32f), brick, true);
            Primitive(shrine.transform, "Entrance wall right pier", PrimitiveType.Cube,
                new Vector3(5.0f, 2.65f, 6.42f), new Vector3(2.85f, 5.25f, 0.32f), brick, true);
            Primitive(shrine.transform, "Entry lintel above open arch", PrimitiveType.Cube,
                new Vector3(0f, 5.62f, 6.42f), new Vector3(7.15f, 0.85f, 0.32f), brick, true);
            // Replace the flat square doorway trim with a carved, pointed brick
            // portal and a thin gilded inner moulding like the temple photo.
            Primitive(shrine.transform, "Carved stone portal left jamb", PrimitiveType.Cube,
                new Vector3(-2.02f, 1.48f, 6.12f), new Vector3(0.50f, 2.96f, 0.52f), sandstone, true);
            Primitive(shrine.transform, "Carved stone portal right jamb", PrimitiveType.Cube,
                new Vector3(2.02f, 1.48f, 6.12f), new Vector3(0.50f, 2.96f, 0.52f), sandstone, true);
            Primitive(shrine.transform, "Portal left carved capital", PrimitiveType.Cube,
                new Vector3(-2.02f, 3.02f, 6.12f), new Vector3(0.82f, 0.28f, 0.66f), weatheredBrick, false);
            Primitive(shrine.transform, "Portal right carved capital", PrimitiveType.Cube,
                new Vector3(2.02f, 3.02f, 6.12f), new Vector3(0.82f, 0.28f, 0.66f), weatheredBrick, false);
            CreatePointedMasonryArch(shrine.transform, "Sandstone pointed entrance arch",
                6.12f, 1.77f, 3.02f, 2.10f, 0.54f, 0.48f, sandstone);
            CreatePointedMasonryArch(shrine.transform, "Gilded inner arch moulding",
                6.40f, 1.82f, 3.00f, 2.00f, 0.13f, 0.12f, gold);
            Primitive(shrine.transform, "Carved lotus above entrance", PrimitiveType.Sphere,
                new Vector3(0f, 5.48f, 6.15f), new Vector3(0.56f, 0.36f, 0.12f), gold, false);
            for (int relief = -2; relief <= 2; relief++)
                Primitive(shrine.transform, "Weathered brick entrance frieze", PrimitiveType.Cube,
                    new Vector3(relief * 0.72f, 5.82f, 6.17f), new Vector3(0.54f, 0.18f, 0.13f),
                    relief % 2 == 0 ? sandstone : weatheredBrick, false);

            // Layered brick eaves and finial reproduce the low, stepped temple silhouette.
            CreateEaveRing(shrine.transform, "First broad temple eave", 6.18f, 14.4f, 3.0f, 0.48f, weatheredBrick, true);
            CreateEaveRing(shrine.transform, "Upper stepped temple eave", 6.88f, 11.2f, 1.2f, 0.42f, brick, false);
            Primitive(shrine.transform, "Crown terrace", PrimitiveType.Cube,
                new Vector3(0f, 7.52f, 0f), new Vector3(7.6f, 0.40f, 7.6f), weatheredBrick, false);
            Primitive(shrine.transform, "Pagoda crown drum", PrimitiveType.Cylinder,
                new Vector3(0f, 8.14f, 0f), new Vector3(2.4f, 0.52f, 2.4f), brick, false);
            Primitive(shrine.transform, "Pagoda crown dome", PrimitiveType.Sphere,
                new Vector3(0f, 8.78f, 0f), new Vector3(2.45f, 1.42f, 2.45f), weatheredBrick, false);
            Primitive(shrine.transform, "Golden hti collar", PrimitiveType.Cylinder,
                new Vector3(0f, 9.62f, 0f), new Vector3(1.15f, 0.30f, 1.15f), gold, false);
            Primitive(shrine.transform, "Golden hti spire", PrimitiveType.Cylinder,
                new Vector3(0f, 10.16f, 0f), new Vector3(0.72f, 0.78f, 0.72f), gold, false);
            Primitive(shrine.transform, "Golden hti finial", PrimitiveType.Sphere,
                new Vector3(0f, 10.78f, 0f), new Vector3(0.28f, 0.72f, 0.28f), gold, false);

            // Repeated shallow arch ribs add the vaulted look seen in the reference interiors.
            for (int rib = 0; rib < 4; rib++)
            {
                float z = 4.3f - rib * 3.0f;
                for (int segment = 0; segment <= 10; segment++)
                {
                    float angle = Mathf.PI * segment / 10f;
                    float x = Mathf.Cos(angle) * 5.95f;
                    float y = 5.58f + Mathf.Sin(angle) * 1.48f;
                    GameObject block = Primitive(shrine.transform, "Carved vault arch block", PrimitiveType.Cube,
                        new Vector3(x, y, z), new Vector3(0.52f, 0.72f, 0.48f), sandstone, false);
                    block.transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Cos(angle) * 65f);
                }
            }

            // A recessed pointed altar niche, layered gold frame, and dark bronze
            // backing create the deep glowing shrine seen in the interior photos.
            Primitive(shrine.transform, "Gilded Buddha altar backing", PrimitiveType.Cube,
                new Vector3(0f, 3.25f, -6.18f), new Vector3(4.85f, 5.55f, 0.12f),
                new Color(0.43f, 0.23f, 0.12f), false);
            CreatePointedMasonryArch(shrine.transform, "Carved altar niche arch",
                -6.07f, 2.12f, 2.40f, 2.58f, 0.40f, 0.30f, weatheredBrick);
            CreatePointedMasonryArch(shrine.transform, "Gilded altar niche fillet",
                -5.87f, 1.96f, 2.45f, 2.45f, 0.15f, 0.12f, gold);
            for (int ray = 0; ray < 11; ray++)
            {
                float angle = Mathf.Lerp(-72f, 72f, ray / 10f);
                float radians = angle * Mathf.Deg2Rad;
                Vector3 rayPosition = new Vector3(Mathf.Sin(radians) * 1.52f,
                    3.35f + Mathf.Cos(radians) * 1.72f, -5.78f);
                GameObject rayBlock = Primitive(shrine.transform, "Aureole carved gold ray",
                    PrimitiveType.Cube, rayPosition, new Vector3(0.09f, 0.72f, 0.07f), gold, false);
                rayBlock.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }

            // Side alcoves, lamp stands and a central red prayer mat keep the room bright and legible.
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(shrine.transform, "Side alcove niche", PrimitiveType.Cube,
                    new Vector3(side * 6.19f, 3.1f, 1.8f), new Vector3(0.08f, 2.8f, 2.1f),
                    new Color(0.31f, 0.16f, 0.11f), false);
                Primitive(shrine.transform, "Carved niche sill", PrimitiveType.Cube,
                    new Vector3(side * 6.08f, 1.8f, 1.8f), new Vector3(0.42f, 0.16f, 2.35f), sandstone, false);
                GameObject lamp = new GameObject("Offering lantern");
                lamp.transform.SetParent(shrine.transform, false);
                lamp.transform.localPosition = new Vector3(side * 4.55f, 0f, -0.8f);
                Primitive(lamp.transform, "Dark timber lamp base", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.5f, 0f), new Vector3(0.28f, 0.5f, 0.28f), darkWood, true);
                GameObject flame = Primitive(lamp.transform, "Warm lantern glass", PrimitiveType.Sphere,
                    new Vector3(0f, 1.2f, 0f), new Vector3(0.32f, 0.44f, 0.32f), new Color(1f, 0.68f, 0.28f), false);
                Light warmLight = flame.AddComponent<Light>();
                warmLight.type = LightType.Point; warmLight.color = new Color(1f, 0.71f, 0.42f);
                warmLight.intensity = 1.35f; warmLight.range = 12f; warmLight.shadows = LightShadows.None;
            }
            CreateShrineGuardian(shrine.transform, -1, new Color(0.18f, 0.36f, 0.43f), gold);
            CreateShrineGuardian(shrine.transform, 1, new Color(0.25f, 0.30f, 0.48f), gold);
            Primitive(shrine.transform, "Red woven prayer mat", PrimitiveType.Cube,
                new Vector3(0f, 0.20f, 1.15f), new Vector3(3.1f, 0.07f, 2.0f), new Color(0.46f, 0.16f, 0.12f), false);
            Primitive(shrine.transform, "Prayer mat gold border front", PrimitiveType.Cube,
                new Vector3(0f, 0.245f, 2.1f), new Vector3(3.1f, 0.035f, 0.075f), gold, false);
            Primitive(shrine.transform, "Prayer mat gold border back", PrimitiveType.Cube,
                new Vector3(0f, 0.245f, 0.2f), new Vector3(3.1f, 0.035f, 0.075f), gold, false);

            // A simple, clearly recognizable seated golden Buddha faces the entrance.
            Primitive(shrine.transform, "Buddha lotus pedestal base", PrimitiveType.Cylinder,
                new Vector3(0f, 0.50f, -4.55f), new Vector3(4.0f, 0.34f, 3.2f), darkWood, true);
            Primitive(shrine.transform, "Buddha lotus pedestal gold band", PrimitiveType.Cylinder,
                new Vector3(0f, 0.80f, -4.55f), new Vector3(3.45f, 0.34f, 2.8f), gold, true);
            Primitive(shrine.transform, "Raised Buddha throne", PrimitiveType.Cube,
                new Vector3(0f, 1.15f, -4.58f), new Vector3(3.2f, 0.52f, 2.45f), new Color(0.39f, 0.20f, 0.12f), true);
            Primitive(shrine.transform, "Lotus seat", PrimitiveType.Sphere,
                new Vector3(0f, 1.55f, -4.5f), new Vector3(2.05f, 0.58f, 1.15f), gold, false);
            Primitive(shrine.transform, "Buddha crossed legs", PrimitiveType.Sphere,
                new Vector3(0f, 1.78f, -4.42f), new Vector3(1.55f, 0.42f, 0.94f), gold, false);
            Primitive(shrine.transform, "Buddha torso", PrimitiveType.Sphere,
                new Vector3(0f, 2.65f, -4.56f), new Vector3(0.91f, 1.22f, 0.70f), gold, false);
            Primitive(shrine.transform, "Buddha left shoulder", PrimitiveType.Sphere,
                new Vector3(-0.68f, 2.95f, -4.48f), new Vector3(0.43f, 0.62f, 0.48f), gold, false);
            Primitive(shrine.transform, "Buddha right shoulder", PrimitiveType.Sphere,
                new Vector3(0.68f, 2.95f, -4.48f), new Vector3(0.43f, 0.62f, 0.48f), gold, false);
            Primitive(shrine.transform, "Buddha head", PrimitiveType.Sphere,
                new Vector3(0f, 3.77f, -4.5f), new Vector3(0.60f, 0.71f, 0.55f), gold, false);
            // Fine facial features make the golden figure read clearly as a Buddha
            // from the doorway and from the central prayer mat.
            Color faceShadow = new Color(0.30f, 0.18f, 0.10f);
            Primitive(shrine.transform, "Buddha left eye", PrimitiveType.Sphere,
                new Vector3(-0.19f, 3.87f, -4.205f), new Vector3(0.085f, 0.045f, 0.035f), faceShadow, false);
            Primitive(shrine.transform, "Buddha right eye", PrimitiveType.Sphere,
                new Vector3(0.19f, 3.87f, -4.205f), new Vector3(0.085f, 0.045f, 0.035f), faceShadow, false);
            Primitive(shrine.transform, "Buddha nose", PrimitiveType.Sphere,
                new Vector3(0f, 3.77f, -4.17f), new Vector3(0.09f, 0.16f, 0.09f), gold, false);
            Primitive(shrine.transform, "Buddha calm smile", PrimitiveType.Sphere,
                new Vector3(0f, 3.60f, -4.205f), new Vector3(0.14f, 0.035f, 0.035f), faceShadow, false);
            Primitive(shrine.transform, "Buddha forehead urna", PrimitiveType.Sphere,
                new Vector3(0f, 4.02f, -4.205f), new Vector3(0.055f, 0.055f, 0.04f), gold, false);
            Primitive(shrine.transform, "Buddha ushnisha", PrimitiveType.Sphere,
                new Vector3(0f, 4.37f, -4.5f), new Vector3(0.25f, 0.32f, 0.25f), gold, false);
            Primitive(shrine.transform, "Buddha left ear", PrimitiveType.Sphere,
                new Vector3(-0.58f, 3.72f, -4.48f), new Vector3(0.12f, 0.23f, 0.12f), gold, false);
            Primitive(shrine.transform, "Buddha right ear", PrimitiveType.Sphere,
                new Vector3(0.58f, 3.72f, -4.48f), new Vector3(0.12f, 0.23f, 0.12f), gold, false);
            Primitive(shrine.transform, "Buddha lap left hand", PrimitiveType.Sphere,
                new Vector3(-0.23f, 2.10f, -3.79f), new Vector3(0.32f, 0.16f, 0.34f), gold, false);
            Primitive(shrine.transform, "Buddha lap right hand", PrimitiveType.Sphere,
                new Vector3(0.23f, 2.18f, -3.79f), new Vector3(0.32f, 0.16f, 0.34f), gold, false);
            Primitive(shrine.transform, "Buddha aureole", PrimitiveType.Sphere,
                new Vector3(0f, 3.23f, -5.10f), new Vector3(1.90f, 2.55f, 0.24f),
                new Color(0.78f, 0.48f, 0.18f), false);
            Primitive(shrine.transform, "Aureole inner gold edge", PrimitiveType.Sphere,
                new Vector3(0f, 3.23f, -5.23f), new Vector3(1.55f, 2.20f, 0.13f), gold, false);

            GameObject prayerPoint = new GameObject("Prayer mat • interact to pray before the Buddha");
            prayerPoint.transform.SetParent(shrine.transform, false);
            prayerPoint.transform.localPosition = new Vector3(0f, 0.85f, 0.5f);
            prayerPoint.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            SphereCollider prayerTrigger = prayerPoint.AddComponent<SphereCollider>();
            prayerTrigger.isTrigger = true; prayerTrigger.radius = 2.0f;
            WorldInteractable prayer = prayerPoint.AddComponent<WorldInteractable>();
            prayer.kind = WorldInteractable.InteractionKind.Pray;
            prayer.title = "Offer a respectful prayer";
            prayer.description = "Press E to kneel for a quiet moment before the Buddha.";

            GameObject shrineLight = new GameObject("Daylight in Buddha sanctuary");
            shrineLight.transform.SetParent(shrine.transform, false);
            shrineLight.transform.localPosition = new Vector3(0f, 5.1f, 1.3f);
            Light fill = shrineLight.AddComponent<Light>();
            fill.type = LightType.Point; fill.color = new Color(1f, 0.81f, 0.57f);
            fill.intensity = 2.15f; fill.range = 20f; fill.shadows = LightShadows.None;
        }

        private static void CreateOpenFoundationCourse(Transform parent, string name, float outerSize,
            float bandWidth, float y, float height, float entranceGapHalfWidth, Color color, bool collider)
        {
            float half = outerSize * 0.5f;
            float sideOffset = half - bandWidth * 0.5f;
            float sideLength = outerSize - bandWidth * 2f;
            Primitive(parent, name + " • rear", PrimitiveType.Cube,
                new Vector3(0f, y, -sideOffset), new Vector3(outerSize, height, bandWidth), color, collider);
            Primitive(parent, name + " • left side", PrimitiveType.Cube,
                new Vector3(-sideOffset, y, 0f), new Vector3(bandWidth, height, sideLength), color, collider);
            Primitive(parent, name + " • right side", PrimitiveType.Cube,
                new Vector3(sideOffset, y, 0f), new Vector3(bandWidth, height, sideLength), color, collider);

            float segmentLength = Mathf.Max(0.1f, half - entranceGapHalfWidth);
            float segmentCenter = entranceGapHalfWidth + segmentLength * 0.5f;
            Primitive(parent, name + " • front left", PrimitiveType.Cube,
                new Vector3(-segmentCenter, y, sideOffset), new Vector3(segmentLength, height, bandWidth), color, collider);
            Primitive(parent, name + " • front right", PrimitiveType.Cube,
                new Vector3(segmentCenter, y, sideOffset), new Vector3(segmentLength, height, bandWidth), color, collider);
        }

        /// <summary>Builds a pointed Bagan arch from individually readable stone voussoirs.</summary>
        private static void CreatePointedMasonryArch(Transform parent, string name, float z,
            float halfWidth, float springHeight, float rise, float band, float depth, Color color)
        {
            const int segmentsPerSide = 8;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int segment = 0; segment < segmentsPerSide; segment++)
                {
                    float t0 = (Mathf.PI * 0.5f) * segment / segmentsPerSide;
                    float t1 = (Mathf.PI * 0.5f) * (segment + 1) / segmentsPerSide;
                    Vector2 inner0 = new Vector2(side * halfWidth * Mathf.Cos(t0), springHeight + rise * Mathf.Sin(t0));
                    Vector2 inner1 = new Vector2(side * halfWidth * Mathf.Cos(t1), springHeight + rise * Mathf.Sin(t1));
                    Vector2 outer0 = new Vector2(side * (halfWidth + band) * Mathf.Cos(t0), springHeight + (rise + band) * Mathf.Sin(t0));
                    Vector2 outer1 = new Vector2(side * (halfWidth + band) * Mathf.Cos(t1), springHeight + (rise + band) * Mathf.Sin(t1));
                    Vector2 center = (inner0 + inner1 + outer0 + outer1) * 0.25f;
                    Vector2 tangent = ((inner1 + outer1) - (inner0 + outer0)).normalized;
                    float innerLength = Vector2.Distance(inner0, inner1);
                    float outerLength = Vector2.Distance(outer0, outer1);
                    float blockLength = (innerLength + outerLength) * 0.5f + 0.035f;
                    GameObject stone = Primitive(parent, name + " voussoir", PrimitiveType.Cube,
                        new Vector3(center.x, center.y, z), new Vector3(blockLength, band, depth), color, false);
                    stone.transform.localRotation = Quaternion.Euler(0f, 0f,
                        Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                }
            }
        }

        private static void CreateShrineGuardian(Transform parent, int side, Color robe, Color gold)
        {
            float x = side * 4.35f;
            float z = -3.05f;
            Color skin = new Color(0.58f, 0.36f, 0.22f);
            Color dark = new Color(0.18f, 0.12f, 0.085f);
            Primitive(parent, "Guardian statue brick plinth", PrimitiveType.Cube,
                new Vector3(x, 0.22f, z), new Vector3(1.02f, 0.44f, 0.84f), new Color(0.43f, 0.22f, 0.13f), false);
            Primitive(parent, "Guardian statue gold plinth band", PrimitiveType.Cube,
                new Vector3(x, 0.48f, z), new Vector3(1.08f, 0.10f, 0.88f), gold, false);
            Primitive(parent, "Guardian statue folded robe", PrimitiveType.Cylinder,
                new Vector3(x, 1.05f, z), new Vector3(0.72f, 0.62f, 0.54f), robe, false);
            Primitive(parent, "Guardian statue torso", PrimitiveType.Capsule,
                new Vector3(x, 1.85f, z), new Vector3(0.48f, 0.66f, 0.42f), skin, false);
            Primitive(parent, "Guardian statue sash", PrimitiveType.Cube,
                new Vector3(x, 1.88f, z + 0.34f), new Vector3(0.52f, 0.18f, 0.08f), gold, false);
            for (int arm = -1; arm <= 1; arm += 2)
            {
                Primitive(parent, "Guardian statue arm", PrimitiveType.Capsule,
                    new Vector3(x + arm * 0.44f, 1.80f, z + 0.02f), new Vector3(0.16f, 0.57f, 0.17f), skin, false);
                Primitive(parent, "Guardian statue hand", PrimitiveType.Sphere,
                    new Vector3(x + arm * 0.46f, 1.23f, z + 0.10f), new Vector3(0.18f, 0.20f, 0.16f), gold, false);
            }
            Primitive(parent, "Guardian statue head", PrimitiveType.Sphere,
                new Vector3(x, 2.70f, z + 0.02f), new Vector3(0.36f, 0.42f, 0.34f), skin, false);
            Primitive(parent, "Guardian statue hair", PrimitiveType.Sphere,
                new Vector3(x, 2.93f, z - 0.04f), new Vector3(0.37f, 0.24f, 0.35f), dark, false);
            Primitive(parent, "Guardian statue left eye", PrimitiveType.Sphere,
                new Vector3(x - 0.11f, 2.73f, z + 0.30f), new Vector3(0.045f, 0.035f, 0.025f), dark, false);
            Primitive(parent, "Guardian statue right eye", PrimitiveType.Sphere,
                new Vector3(x + 0.11f, 2.73f, z + 0.30f), new Vector3(0.045f, 0.035f, 0.025f), dark, false);
            Primitive(parent, "Guardian statue crown band", PrimitiveType.Cylinder,
                new Vector3(x, 2.99f, z), new Vector3(0.43f, 0.16f, 0.42f), gold, false);
            Primitive(parent, "Guardian statue pointed crown", PrimitiveType.Cylinder,
                new Vector3(x, 3.28f, z), new Vector3(0.48f, 0.48f, 0.46f), gold, false);
            Primitive(parent, "Guardian statue crown jewel", PrimitiveType.Sphere,
                new Vector3(x, 3.57f, z), new Vector3(0.13f, 0.20f, 0.13f), gold, false);
        }

        private static void CreateEaveRing(Transform parent, string name, float y, float outerSize,
            float bandWidth, float height, Color color, bool collider)
        {
            float sideOffset = outerSize * 0.5f - bandWidth * 0.5f;
            Primitive(parent, name + " • front", PrimitiveType.Cube,
                new Vector3(0f, y, sideOffset), new Vector3(outerSize, height, bandWidth), color, collider);
            Primitive(parent, name + " • back", PrimitiveType.Cube,
                new Vector3(0f, y, -sideOffset), new Vector3(outerSize, height, bandWidth), color, collider);
            float sideLength = outerSize - bandWidth * 2f;
            Primitive(parent, name + " • left", PrimitiveType.Cube,
                new Vector3(-sideOffset, y, 0f), new Vector3(bandWidth, height, sideLength), color, collider);
            Primitive(parent, name + " • right", PrimitiveType.Cube,
                new Vector3(sideOffset, y, 0f), new Vector3(bandWidth, height, sideLength), color, collider);
        }

        private static void CreateHotAirBalloons(Transform parent)
        {
            Color[] fabric = {
                new Color(0.63f, 0.15f, 0.12f), new Color(0.82f, 0.31f, 0.10f),
                new Color(0.48f, 0.18f, 0.16f), new Color(0.85f, 0.52f, 0.18f),
                new Color(0.70f, 0.20f, 0.13f), new Color(0.48f, 0.25f, 0.17f),
                new Color(0.76f, 0.23f, 0.12f), new Color(0.52f, 0.19f, 0.17f),
                new Color(0.88f, 0.40f, 0.12f), new Color(0.58f, 0.20f, 0.15f),
                new Color(0.72f, 0.31f, 0.13f), new Color(0.50f, 0.25f, 0.18f)
            };
            // Keep a few large, truly 3D balloons close enough to the village to
            // read as moving objects in the player's view. The remaining balloons
            // drift farther across the temple plain.
            Vector3[] places = {
                new Vector3(-42f, 0f, 50f), new Vector3(22f, 0f, 57f),
                new Vector3(66f, 0f, 82f), new Vector3(-83f, 0f, 103f),
                new Vector3(-105f, 0f, 158f), new Vector3(-54f, 0f, 124f),
                new Vector3(8f, 0f, 175f), new Vector3(73f, 0f, 132f),
                new Vector3(125f, 0f, 181f), new Vector3(158f, 0f, 79f),
                new Vector3(-84f, 0f, 207f), new Vector3(102f, 0f, 91f)
            };
            for (int i = 0; i < places.Length; i++)
            {
                Vector3 ground = places[i];
                ground.y = GroundHeight(ground.x, ground.z);
                GameObject balloon = new GameObject("Bagan hot-air balloon " + (i + 1));
                balloon.transform.SetParent(parent, false);
                balloon.transform.position = ground + Vector3.up * (i < 4 ? 36f + i * 2.5f : 27f + (i % 4) * 5.2f);
                float size = i == 1 ? 2.15f : i < 4 ? 1.55f : (i > 8 ? 0.72f : 0.92f);
                balloon.transform.localScale = Vector3.one * size;
                Primitive(balloon.transform, "Handwoven balloon envelope", PrimitiveType.Sphere,
                    new Vector3(0f, 2.85f, 0f), new Vector3(2.65f, 3.45f, 2.45f), fabric[i], false);
                Primitive(balloon.transform, "Golden fabric panel", PrimitiveType.Sphere,
                    new Vector3(-0.22f, 2.88f, 0.16f), new Vector3(1.65f, 3.28f, 2.34f),
                    Color.Lerp(fabric[i], new Color(0.98f, 0.68f, 0.23f), 0.35f), false);
                Primitive(balloon.transform, "Painted golden festival medallion", PrimitiveType.Sphere,
                    new Vector3(0f, 3.15f, 2.18f), new Vector3(0.62f, 0.76f, 0.09f), new Color(0.99f, 0.73f, 0.25f), false);
                Primitive(balloon.transform, "Envelope throat", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.20f, 0f), new Vector3(0.42f, 0.28f, 0.42f), fabric[i], false);
                Primitive(balloon.transform, "Woven gondola", PrimitiveType.Cube,
                    new Vector3(0f, -1.10f, 0f), new Vector3(1.12f, 0.72f, 0.88f), new Color(0.34f, 0.20f, 0.12f), false);
                for (int rope = -1; rope <= 1; rope += 2)
                for (int side = -1; side <= 1; side += 2)
                {
                    Primitive(balloon.transform, "Basket suspension rope", PrimitiveType.Cylinder,
                        new Vector3(side * 0.40f, -0.35f, rope * 0.30f), new Vector3(0.025f, 0.53f, 0.025f),
                        new Color(0.30f, 0.20f, 0.12f), false);
                }
                BaganBalloonDrift drift = balloon.AddComponent<BaganBalloonDrift>();
                float travelRadius = i < 4 ? 15f + i * 1.5f : 8f + (i % 3) * 2f;
                float driftSpeed = 0.068f + (i % 4) * 0.006f;
                drift.Initialize(balloon.transform.position, driftSpeed, i * 1.37f, travelRadius);
            }
        }

        private static void CreatePagoda(Transform parent, string name, Vector3 position, float width, Color brickColor, bool gilded)
        {
            GameObject temple = new GameObject(name); temple.transform.SetParent(parent,false); temple.transform.position = position;
            float unit = width / 8.5f;
            Color brick = gilded ? new Color(0.65f,0.48f,0.24f) : brickColor;
            Color trim = gilded ? new Color(0.88f,0.68f,0.30f) : new Color(0.72f,0.47f,0.30f);
            Primitive(temple.transform,"Square brick plinth",PrimitiveType.Cube,new Vector3(0f,0.38f,0f),new Vector3(8.5f,0.76f,8.5f),brick,true);
            Primitive(temple.transform,"First terrace",PrimitiveType.Cube,new Vector3(0f,0.95f,0f),new Vector3(7.3f,0.42f,7.3f),trim,true);
            Primitive(temple.transform,"Second terrace",PrimitiveType.Cube,new Vector3(0f,1.38f,0f),new Vector3(6.2f,0.42f,6.2f),brick,true);
            Primitive(temple.transform,"Upper terrace",PrimitiveType.Cube,new Vector3(0f,1.81f,0f),new Vector3(5.15f,0.42f,5.15f),trim,true);
            Primitive(temple.transform,"Brick sanctuary",PrimitiveType.Cube,new Vector3(0f,3.35f,0f),new Vector3(4.2f,2.75f,4.2f),brick,true);
            Primitive(temple.transform,"West recessed doorway",PrimitiveType.Cube,new Vector3(0f,2.7f,2.115f),new Vector3(1.05f,2.0f,0.06f),new Color(0.23f,0.16f,0.12f),false);
            Primitive(temple.transform,"Doorway lintel",PrimitiveType.Cube,new Vector3(0f,3.78f,2.2f),new Vector3(1.5f,0.20f,0.18f),trim,false);
            float[] tier = { 4.85f,5.26f,5.67f,6.08f,6.49f,6.90f };
            float[] widthAt = { 4.65f,4.05f,3.48f,2.90f,2.34f,1.82f };
            for (int i = 0; i < tier.Length; i++)
                Primitive(temple.transform,"Stepped temple superstructure",PrimitiveType.Cube,new Vector3(0f,tier[i],0f),new Vector3(widthAt[i],0.48f,widthAt[i]),i % 2 == 0 ? brick : trim,false);
            if (gilded)
                Primitive(temple.transform,"Bell dome",PrimitiveType.Sphere,new Vector3(0f,7.85f,0f),new Vector3(1.75f,1.65f,1.75f),new Color(0.86f,0.64f,0.25f),false);
            else
            {
                Primitive(temple.transform,"Bell dome drum",PrimitiveType.Cylinder,new Vector3(0f,7.42f,0f),new Vector3(1.28f,0.55f,1.28f),trim,false);
                Primitive(temple.transform,"Bell dome",PrimitiveType.Sphere,new Vector3(0f,8.0f,0f),new Vector3(1.55f,1.45f,1.55f),brick,false);
            }
            Primitive(temple.transform,"Dome collar",PrimitiveType.Cylinder,new Vector3(0f,8.92f,0f),new Vector3(0.82f,0.22f,0.82f),trim,false);
            Primitive(temple.transform,"Conical spire",PrimitiveType.Cylinder,new Vector3(0f,9.55f,0f),new Vector3(0.62f,0.82f,0.62f),gilded ? trim : brick,false);
            Primitive(temple.transform,"Hti finial",PrimitiveType.Sphere,new Vector3(0f,10.18f,0f),new Vector3(0.24f,0.68f,0.24f),new Color(0.89f,0.68f,0.30f),false);
            temple.transform.localScale = new Vector3(unit,unit,unit);
        }

        private static void CreateTransport(Transform root)
        {
            Vector3 garagePos = new Vector3(-30f, Height(-30f,-25f), -25f);
            GameObject garage = new GameObject("Nyaung U Carriage Yard • Burmese horse cart rentals and sales"); garage.transform.SetParent(root,false); garage.transform.position=garagePos;
            Primitive(garage.transform,"Teak yard sign",PrimitiveType.Cube,new Vector3(0f,3.8f,0f),new Vector3(9f,0.45f,0.35f),new Color(0.39f,0.25f,0.14f),true);
            Primitive(garage.transform,"Timber shade awning",PrimitiveType.Cube,new Vector3(0f,3.1f,2.8f),new Vector3(9f,0.3f,3.8f),new Color(0.58f,0.42f,0.24f),true);
            Primitive(garage.transform,"Service counter",PrimitiveType.Cube,new Vector3(0f,0.6f,4.2f),new Vector3(3f,1.2f,1f),new Color(0.32f,0.22f,0.13f),true);
            GameObject garagePrompt=new GameObject("Open vehicle showroom"); garagePrompt.transform.SetParent(garage.transform,false); garagePrompt.transform.localPosition=new Vector3(0f,0.8f,3f);
            SphereCollider garageRange=garagePrompt.AddComponent<SphereCollider>(); garageRange.isTrigger=true; garageRange.radius=2f;
            WorldInteractable garageAction=garagePrompt.AddComponent<WorldInteractable>(); garageAction.kind=WorldInteractable.InteractionKind.Garage; garageAction.title="Vehicle showroom";
            CreateHorseStable(root, new Vector3(-46f, Height(-46f,-21f), -21f));

            for (int i=0;i<3;i++)
            {
                Vector3 stopPosition=WorldLocationCatalog.BusStop(i);
                string stopName = WorldLocationCatalog.StopName(i);
                GameObject stop=new GameObject(stopName + " bus stop"); stop.transform.SetParent(root,false); stop.transform.position=stopPosition;
                Vector3 stopDirection=WorldLocationCatalog.RoutePosition(i,WorldLocationCatalog.NextStop(i),0.01f)-stopPosition;
                stop.transform.rotation=Quaternion.LookRotation(new Vector3(stopDirection.x,0f,stopDirection.z).normalized,Vector3.up);
                const float shelterSideOffset=3.9f;
                Primitive(stop.transform,"Teak shelter roof",PrimitiveType.Cube,new Vector3(shelterSideOffset,2.35f,0f),new Vector3(3.6f,0.20f,2f),new Color(0.30f,0.19f,0.12f),true);
                Primitive(stop.transform,"Raised shelter eave",PrimitiveType.Cube,new Vector3(shelterSideOffset,2.55f,0f),new Vector3(2.65f,0.14f,1.5f),new Color(0.52f,0.32f,0.19f),false);
                for(int postX=-1;postX<=1;postX+=2)
                    for(int postZ=-1;postZ<=1;postZ+=2)
                        Primitive(stop.transform,"Timber shelter post",PrimitiveType.Cylinder,new Vector3(shelterSideOffset+postX*1.35f,1.12f,postZ*0.72f),new Vector3(0.11f,1.12f,0.11f),new Color(0.30f,0.20f,0.13f),true);
                Primitive(stop.transform,"Waiting bench",PrimitiveType.Cube,new Vector3(shelterSideOffset,0.62f,-0.43f),new Vector3(1.8f,0.16f,0.48f),new Color(0.38f,0.24f,0.13f),true);
                GameObject benchSitPoint=new GameObject("Bench sitting position"); benchSitPoint.transform.SetParent(stop.transform,false); benchSitPoint.transform.localPosition=new Vector3(shelterSideOffset,0f,-0.43f);
                WorldSeat benchSeat=benchSitPoint.AddComponent<WorldSeat>(); benchSeat.sitPoint=benchSitPoint.transform; benchSeat.seatName=stopName+" bus stop bench";
                GameObject benchStandPoint=new GameObject("Bench standing position"); benchStandPoint.transform.SetParent(stop.transform,false); benchStandPoint.transform.localPosition=new Vector3(shelterSideOffset,0f,0.95f); benchSeat.standPoint=benchStandPoint.transform;
                Primitive(stop.transform,"Stop post",PrimitiveType.Cylinder,new Vector3(shelterSideOffset+1.65f,0.95f,0f),new Vector3(0.10f,0.95f,0.10f),new Color(0.34f,0.24f,0.14f),true);
                Primitive(stop.transform,"Route marker",PrimitiveType.Cube,new Vector3(shelterSideOffset+1.65f,1.95f,0f),new Vector3(0.56f,0.52f,0.12f),new Color(0.88f,0.69f,0.32f),false);
                GameObject prompt=new GameObject("Read bus timetable"); prompt.transform.SetParent(stop.transform,false); prompt.transform.localPosition=new Vector3(shelterSideOffset,0.3f,0f);
                SphereCollider trigger=prompt.AddComponent<SphereCollider>(); trigger.isTrigger=true; trigger.radius=2f;
                WorldInteractable action=prompt.AddComponent<WorldInteractable>(); action.kind=WorldInteractable.InteractionKind.BusStop; action.stopIndex=i; action.title="Bus timetable";
            }

            Vector3 firstStop=WorldLocationCatalog.BusStop(0);
            GameObject bus=new GameObject("Bagan local shuttle • route A"); bus.transform.SetParent(root,false); bus.transform.position=firstStop-Vector3.up*0.2f;
            Vector3 firstTravel=WorldLocationCatalog.RoutePosition(0,1,0.01f)-firstStop;
            bus.transform.rotation=Quaternion.LookRotation(new Vector3(firstTravel.x,0f,firstTravel.z).normalized,Vector3.up);
            Rigidbody busBody=bus.AddComponent<Rigidbody>(); busBody.isKinematic=true; busBody.useGravity=false;

            // The shell has separate wall colliders so the right-side boarding door stays clear.
            AddBusCollider(bus.transform,new Vector3(0f,0.28f,0f),new Vector3(2.12f,0.18f,5.9f));
            AddBusCollider(bus.transform,new Vector3(0f,2.62f,0f),new Vector3(2.12f,0.16f,5.9f));
            AddBusCollider(bus.transform,new Vector3(-1.08f,1.38f,-1.75f),new Vector3(0.14f,2.52f,2.4f));
            AddBusCollider(bus.transform,new Vector3(-1.08f,1.38f,1.95f),new Vector3(0.14f,2.52f,2.05f));
            AddBusCollider(bus.transform,new Vector3(1.08f,1.38f,-1.75f),new Vector3(0.14f,2.52f,2.4f));
            AddBusCollider(bus.transform,new Vector3(1.08f,1.38f,2.05f),new Vector3(0.14f,2.52f,1.85f));
            AddBusCollider(bus.transform,new Vector3(0f,1.38f,2.94f),new Vector3(2.12f,2.52f,0.14f));
            AddBusCollider(bus.transform,new Vector3(0f,1.38f,-2.94f),new Vector3(2.12f,2.52f,0.14f));

            Color busGreen=new Color(0.61f,0.69f,0.48f);
            Color busDark=new Color(0.16f,0.29f,0.31f);
            Color seatColor=new Color(0.34f,0.32f,0.22f);
            Primitive(bus.transform,"Lower body and wheel arch",PrimitiveType.Cube,new Vector3(0f,0.78f,0f),new Vector3(2.25f,0.95f,6.05f),busGreen,false);
            Primitive(bus.transform,"Roof cap",PrimitiveType.Cube,new Vector3(0f,2.7f,0f),new Vector3(2.3f,0.18f,6.15f),new Color(0.70f,0.73f,0.59f),false);
            Primitive(bus.transform,"Front windshield",PrimitiveType.Cube,new Vector3(0f,1.96f,2.87f),new Vector3(1.91f,0.9f,0.035f),busDark,false);
            Primitive(bus.transform,"Rear window",PrimitiveType.Cube,new Vector3(0f,1.95f,-2.87f),new Vector3(1.8f,0.78f,0.035f),busDark,false);
            for(int side=-1;side<=1;side+=2)
            {
                for(int z=-2;z<=2;z++)
                {
                    float windowZ=z*0.83f;
                    if(side==1 && windowZ>0.05f && windowZ<1.55f) continue;
                    Primitive(bus.transform,"Passenger window",PrimitiveType.Cube,new Vector3(side*1.145f,1.95f,windowZ),new Vector3(0.035f,0.78f,0.69f),busDark,false);
                    Primitive(bus.transform,"Window mullion",PrimitiveType.Cube,new Vector3(side*1.17f,1.95f,windowZ+0.39f),new Vector3(0.04f,0.84f,0.035f),busGreen,false);
                }
                for(int z=-1;z<=1;z+=2)
                    Primitive(bus.transform,"Bus wheel",PrimitiveType.Cylinder,new Vector3(side*1.12f,0.42f,z*1.85f),new Vector3(0.48f,0.16f,0.48f),new Color(0.07f,0.08f,0.075f),false).transform.localRotation=Quaternion.Euler(0f,0f,90f);
            }
            Primitive(bus.transform,"Front bumper",PrimitiveType.Cube,new Vector3(0f,0.42f,3.03f),new Vector3(2.22f,0.22f,0.22f),new Color(0.20f,0.22f,0.20f),false);
            Primitive(bus.transform,"Route display",PrimitiveType.Cube,new Vector3(0f,2.32f,2.91f),new Vector3(0.82f,0.24f,0.09f),new Color(0.11f,0.16f,0.13f),false);
            Primitive(bus.transform,"Route badge",PrimitiveType.Cube,new Vector3(0f,1.03f,3.075f),new Vector3(0.72f,0.28f,0.035f),new Color(0.83f,0.67f,0.32f),false);
            Primitive(bus.transform,"Interior aisle",PrimitiveType.Cube,new Vector3(0f,0.42f,-0.05f),new Vector3(0.72f,0.08f,4.9f),new Color(0.29f,0.28f,0.22f),false);
            for(int row=0;row<4;row++)
            {
                float z=1.45f-row*1.05f;
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*0.63f;
                    Primitive(bus.transform,"Passenger seat cushion",PrimitiveType.Cube,new Vector3(x,0.62f,z),new Vector3(0.68f,0.16f,0.78f),seatColor,false);
                    Primitive(bus.transform,"Passenger seat back",PrimitiveType.Cube,new Vector3(x,1.0f,z-0.32f),new Vector3(0.68f,0.68f,0.16f),seatColor,false);
                    Primitive(bus.transform,"Seat grab rail",PrimitiveType.Cylinder,new Vector3(x,1.42f,z-0.2f),new Vector3(0.045f,0.25f,0.045f),new Color(0.70f,0.62f,0.38f),false);
                }
            }
            for(int poleZ=-1;poleZ<=1;poleZ++)
                Primitive(bus.transform,"Overhead handrail",PrimitiveType.Cylinder,new Vector3(0f,2.38f,poleZ*1.0f),new Vector3(0.055f,0.93f,0.055f),new Color(0.77f,0.66f,0.40f),false).transform.localRotation=Quaternion.Euler(0f,0f,90f);

            GameObject doorGroup=new GameObject("Automatic passenger doors"); doorGroup.transform.SetParent(bus.transform,false);
            GameObject frontLeaf=Primitive(doorGroup.transform,"Sliding door front leaf",PrimitiveType.Cube,new Vector3(1.16f,1.45f,1.08f),new Vector3(0.07f,1.95f,0.47f),new Color(0.15f,0.28f,0.31f),false);
            GameObject rearLeaf=Primitive(doorGroup.transform,"Sliding door rear leaf",PrimitiveType.Cube,new Vector3(1.16f,1.45f,0.62f),new Vector3(0.07f,1.95f,0.47f),new Color(0.15f,0.28f,0.31f),false);
            BusDoorAnimator doorAnimator=bus.AddComponent<BusDoorAnimator>(); doorAnimator.frontLeaf=frontLeaf.transform; doorAnimator.rearLeaf=rearLeaf.transform;

            GameObject driverSeat=new GameObject("Driver seat"); driverSeat.transform.SetParent(bus.transform,false); driverSeat.transform.localPosition=new Vector3(0f,0.37f,2.12f);
            Primitive(bus.transform,"Driver cushion",PrimitiveType.Cube,new Vector3(0f,0.62f,2.0f),new Vector3(0.72f,0.16f,0.65f),new Color(0.28f,0.29f,0.24f),false);
            Primitive(bus.transform,"Steering wheel",PrimitiveType.Cylinder,new Vector3(0f,1.55f,2.38f),new Vector3(0.46f,0.055f,0.46f),new Color(0.08f,0.09f,0.08f),false);
            Primitive(bus.transform,"Dashboard",PrimitiveType.Cube,new Vector3(0f,1.2f,2.66f),new Vector3(1.65f,0.34f,0.32f),new Color(0.17f,0.20f,0.18f),false);
            CreateSeatedBusCharacter(bus.transform,"Shuttle driver",new Vector3(0f,0.37f,2.12f),1,0,1);
            CreateSeatedBusCharacter(bus.transform,"Rider • Old Bagan",new Vector3(-0.63f,0.39f,1.1f),2,1,2);
            CreateSeatedBusCharacter(bus.transform,"Rider • New Bagan",new Vector3(0.63f,0.39f,-0.25f),0,2,3);
            CreateSeatedBusCharacter(bus.transform,"Rider • Nyaung U",new Vector3(-0.63f,0.39f,-1.36f),3,0,0);

            GameObject passengerSeat=new GameObject("Passenger seat"); passengerSeat.transform.SetParent(bus.transform,false); passengerSeat.transform.localPosition=new Vector3(0.18f,0.07f,-1.95f);
            Primitive(bus.transform,"Passenger cushion",PrimitiveType.Cube,new Vector3(0.18f,0.61f,-1.95f),new Vector3(0.68f,0.16f,0.7f),new Color(0.39f,0.34f,0.23f),false);
            SphereCollider boardingRange=bus.AddComponent<SphereCollider>(); boardingRange.isTrigger=true; boardingRange.center=new Vector3(1.65f,0.85f,0.83f); boardingRange.radius=2.1f;
            WorldInteractable boardingAction=bus.AddComponent<WorldInteractable>(); boardingAction.kind=WorldInteractable.InteractionKind.BusVehicle; boardingAction.title="Bagan route A shuttle"; boardingAction.description="Board when the doors open";
            BusRouteVehicle routeBus=bus.AddComponent<BusRouteVehicle>(); routeBus.passengerSeat=passengerSeat.transform;
        }

        private static void CreateHorseStable(Transform parent, Vector3 position)
        {
            GameObject stable = new GameObject("Nyaung U Horse Stable • chestnut, dark bay and pinto rentals");
            stable.transform.SetParent(parent, false);
            stable.transform.position = position;
            Color timber = new Color(0.30f,0.18f,0.10f);
            Color rail = new Color(0.43f,0.28f,0.15f);
            Color thatch = new Color(0.47f,0.34f,0.19f);
            Primitive(stable.transform,"Packed earth horse paddock",PrimitiveType.Cube,new Vector3(0f,-0.05f,0f),new Vector3(13f,0.10f,12f),new Color(0.48f,0.39f,0.25f),true);
            for (int side=-1;side<=1;side+=2)
            {
                for (int post=-2;post<=2;post++)
                    Primitive(stable.transform,"Paddock fence post",PrimitiveType.Cylinder,new Vector3(side*6.1f,0.68f,post*2.45f),new Vector3(0.17f,0.72f,0.17f),timber,true);
                for (int railIndex=0;railIndex<2;railIndex++)
                    Primitive(stable.transform,"Split timber paddock rail",PrimitiveType.Cube,new Vector3(side*6.1f,0.42f+railIndex*0.53f,0f),new Vector3(0.14f,0.12f,10.0f),rail,true);
            }
            for (int post=-2;post<=2;post++)
                Primitive(stable.transform,"Rear paddock fence post",PrimitiveType.Cylinder,new Vector3(post*2.45f,0.68f,-5.0f),new Vector3(0.17f,0.72f,0.17f),timber,true);
            for (int railIndex=0;railIndex<2;railIndex++)
                Primitive(stable.transform,"Rear paddock rail",PrimitiveType.Cube,new Vector3(0f,0.42f+railIndex*0.53f,-5.0f),new Vector3(10.0f,0.12f,0.14f),rail,true);
            Primitive(stable.transform,"Stable shelter roof",PrimitiveType.Cube,new Vector3(0f,3.25f,-3.6f),new Vector3(9.0f,0.28f,3.2f),thatch,true);
            Primitive(stable.transform,"Stable ridge cap",PrimitiveType.Cube,new Vector3(0f,3.48f,-3.6f),new Vector3(9.2f,0.16f,0.30f),timber,false);
            for (int stall=-1;stall<=1;stall++)
            {
                float x=stall*3.0f;
                Primitive(stable.transform,"Stable timber post",PrimitiveType.Cylinder,new Vector3(x-1.42f,1.40f,-3.8f),new Vector3(0.15f,1.45f,0.15f),timber,true);
                Primitive(stable.transform,"Stable timber post",PrimitiveType.Cylinder,new Vector3(x+1.42f,1.40f,-3.8f),new Vector3(0.15f,1.45f,0.15f),timber,true);
                if (stall < 1)
                    Primitive(stable.transform,"Stall divider",PrimitiveType.Cube,new Vector3(x+1.5f,0.76f,-2.8f),new Vector3(0.12f,1.48f,2.15f),rail,true);
                WorldVehicleFactory.CreateHorsePreview(stable.transform,new Vector3(x,0.02f,-1.65f),stall+1);
            }
            Primitive(stable.transform,"Stable rental sign",PrimitiveType.Cube,new Vector3(0f,2.35f,5.55f),new Vector3(5.0f,1.15f,0.20f),new Color(0.27f,0.15f,0.08f),true);
            Primitive(stable.transform,"Sign top gold rule",PrimitiveType.Cube,new Vector3(0f,2.87f,5.67f),new Vector3(4.6f,0.045f,0.035f),new Color(0.82f,0.61f,0.26f),false);
            GameObject prompt = new GameObject("Choose a horse • 1, 2 or 3 coins");
            prompt.transform.SetParent(stable.transform,false);
            prompt.transform.localPosition=new Vector3(0f,0.8f,5.45f);
            SphereCollider range=prompt.AddComponent<SphereCollider>(); range.isTrigger=true; range.radius=2.3f;
            WorldInteractable action=prompt.AddComponent<WorldInteractable>(); action.kind=WorldInteractable.InteractionKind.HorseStable; action.title="Nyaung U Horse Stable";
            action.description="Choose a chestnut, dark bay or pinto horse for 1, 2 or 3 coins.";
        }

        private static void AddBusCollider(Transform parent, Vector3 center, Vector3 size)
        {
            BoxCollider collider=parent.gameObject.AddComponent<BoxCollider>();
            collider.center=center; collider.size=size;
        }

        private static void CreateSeatedBusCharacter(Transform bus, string name, Vector3 position, int skin, int hair, int outfit)
        {
            GameObject character=new GameObject(name); character.transform.SetParent(bus,false); character.transform.localPosition=position;
            ProceduralAvatar avatar=PlayerAvatarFactory.Build(character.transform,skin,hair,outfit,true);
            avatar.SetSeated(true);
            character.AddComponent<SeatedBusCharacter>();
        }

        private static void CreatePedestrians(Transform root)
        {
            Vector3[][] routes=
            {
                new[] { new Vector3(-5f,0f,-14f),new Vector3(7f,0f,-13f),new Vector3(12f,0f,-4f),new Vector3(2f,0f,-1f) },
                new[] { new Vector3(16f,0f,22f),new Vector3(27f,0f,20f),new Vector3(30f,0f,9f),new Vector3(19f,0f,7f) },
                new[] { new Vector3(-24f,0f,13f),new Vector3(-13f,0f,20f),new Vector3(-5f,0f,11f),new Vector3(-16f,0f,3f) }
            };
            for(int i=0;i<routes.Length;i++)
            {
                GameObject walker=new GameObject("Nyaung U pedestrian " + (i+1)); walker.transform.SetParent(root,false);
                Vector3 start=routes[i][0]; walker.transform.position=new Vector3(start.x,Height(start.x,start.z),start.z);
                walker.AddComponent<AmbientWalker>().Initialize(routes[i],0,i+1);
            }
        }

        private static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Color color, bool collider)
        {
            GameObject obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition; obj.transform.localScale = localScale;
            Material material = RuntimeMaterial.Create(color, 0.08f);
            Texture2D surface = SurfaceTexture(name);
            if (surface != null)
            {
                material.mainTexture = surface;
                material.color = Color.white;
                float repeatX = Mathf.Clamp(Mathf.Max(localScale.x, localScale.z) / 3.0f, 1f, 8f);
                float repeatY = Mathf.Clamp(Mathf.Max(localScale.y, localScale.z) / 3.0f, 1f, 8f);
                material.mainTextureScale = new Vector2(repeatX, repeatY);
            }
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) { Collider c = obj.GetComponent<Collider>(); if (c != null) UnityEngine.Object.Destroy(c); }
            return obj;
        }

        private static Texture2D SurfaceTexture(string objectName)
        {
            string lower = objectName.ToLowerInvariant();
            // Keep gilded altar details and Buddha ornaments gold instead of
            // accidentally tinting them with the brick wall texture.
            if (lower.Contains("gold") || lower.Contains("gilded") || lower.Contains("aureole")) return null;
            if (lower.Contains("thatch") || lower.Contains("roof") || lower.Contains("awning")) return thatchTexture;
            if (lower.Contains("teak") || lower.Contains("timber") || lower.Contains("woven") || lower.Contains("bamboo") || lower.Contains("wood") || lower.Contains("fence rail")) return teakTexture;
            if (lower.Contains("brick") || lower.Contains("pagoda") || lower.Contains("temple") || lower.Contains("sanctuary") || lower.Contains("terrace") || lower.Contains("plinth") || lower.Contains("spire") || lower.Contains("eave")) return templeBrickTexture;
            if (lower.Contains("earth bank") || lower.Contains("courtyard ground") || lower.Contains("packed earth") || lower.Contains("village lane") || lower.Contains("road shoulder")) return dryFieldTexture;
            return null;
        }

        private static float RiverCenterX(float z)
        {
            float t = Mathf.InverseLerp(285f, -300f, z);
            return -178f + Mathf.Sin(t * Mathf.PI * 2.25f) * 72f + t * 94f;
        }

        private static float DistanceToRoad(Vector2 point)
        {
            float best = float.MaxValue;
            for (int i = 0; i < MainRoadNodes.Length - 1; i++) best = Mathf.Min(best, DistanceToSegment(point, MainRoadNodes[i], MainRoadNodes[i + 1]));
            return best;
        }

        private static float DistanceToPolyline(Vector2 point, Vector2[] nodes)
        {
            float best = float.MaxValue;
            for (int i = 0; i < nodes.Length - 1; i++)
                best = Mathf.Min(best, DistanceToSegment(point, nodes[i], nodes[i + 1]));
            return best;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 delta = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, delta) / Mathf.Max(0.001f, delta.sqrMagnitude));
            return Vector2.Distance(point, a + delta * t);
        }
    }

    public sealed class GameWorldRuntime : MonoBehaviour
    {
        public GameBootstrap game;
        private Light sun;
        private Material skyMaterial;
        private Material nightSkyMaterial;
        private bool usingNightSky;

        public void Initialize(GameBootstrap owner) { game = owner; }

        public void AddLighting(GameSave save)
        {
            GameObject lightObject = new GameObject("Sun • day and night"); lightObject.transform.SetParent(transform, false);
            lightObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            sun = lightObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(1f,0.93f,0.79f); sun.shadows = LightShadows.Soft;
            Shader proceduralSky = Shader.Find("Skybox/Procedural");
            skyMaterial = new Material(proceduralSky) { name = "Continuous procedural Bagan sky" };
            nightSkyMaterial = new Material(proceduralSky) { name = "Night sky" };
            ConfigureProceduralSky(skyMaterial);
            ConfigureProceduralSky(nightSkyMaterial);
            RenderSettings.skybox = skyMaterial;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0012f;
            AudioSource ambience=gameObject.AddComponent<AudioSource>();
            ambience.clip=ProceduralAmbientAudio.CreateWind(); ambience.loop=true; ambience.volume=0.045f; ambience.spatialBlend=0f; ambience.Play();
            if (game != null && game.Save != null) ApplyTimeOfDay();
            else UpdateLighting(save.worldTime);
        }

        private void Update()
        {
            if (game == null || !game.IsInWorld) return;
            if (GameSettings.TimeOfDay == GameSettings.LightingMode.Cycle)
                game.Save.worldTime = (game.Save.worldTime + Time.deltaTime / 720f) % 1f;
            else
                game.Save.worldTime = FixedTimeForMode(GameSettings.TimeOfDay);
            UpdateLighting(game.Save.worldTime);
        }

        public void ApplyTimeOfDay()
        {
            if (game == null || game.Save == null || sun == null) return;
            if (GameSettings.TimeOfDay != GameSettings.LightingMode.Cycle)
                game.Save.worldTime = FixedTimeForMode(GameSettings.TimeOfDay);
            UpdateLighting(game.Save.worldTime);
        }

        private static float FixedTimeForMode(GameSettings.LightingMode mode)
        {
            if (mode == GameSettings.LightingMode.Night) return 0.75f;
            if (mode == GameSettings.LightingMode.Sunset) return 0.44f;
            return 0.25f;
        }

        private static void ConfigureProceduralSky(Material material)
        {
            if (material == null) return;
            if (material.HasProperty("_SunDisk")) material.SetFloat("_SunDisk", 2f);
            if (material.HasProperty("_SunSize")) material.SetFloat("_SunSize", 0.045f);
            if (material.HasProperty("_SunSizeConvergence")) material.SetFloat("_SunSizeConvergence", 5f);
            if (material.HasProperty("_AtmosphereThickness")) material.SetFloat("_AtmosphereThickness", 1.2f);
        }

        private void UpdateLighting(float time)
        {
            float sunAngle = time * 360f - 90f;
            // Put the setting sun over the forward-left horizon from the default
            // spawn view, like the warm Bagan reference panorama.
            sun.transform.rotation = Quaternion.Euler(sunAngle, 145f, 0f);
            float daylight = Mathf.Clamp01((Mathf.Sin(time * Mathf.PI * 2f) + 0.13f) * 1.25f);
            bool shouldUseNightSky = daylight < 0.12f;
            if (shouldUseNightSky != usingNightSky)
            {
                usingNightSky = shouldUseNightSky;
                RenderSettings.skybox = usingNightSky ? nightSkyMaterial : skyMaterial;
            }
            float sunset = Mathf.Max(
                Mathf.Exp(-Mathf.Pow((time - 0.44f) / 0.075f, 2f)),
                Mathf.Exp(-Mathf.Pow((time - 0.56f) / 0.075f, 2f)));
            Color nightSky = new Color(0.10f, 0.15f, 0.27f);
            Color daySky = new Color(0.53f, 0.69f, 0.87f);
            Color sunsetSky = new Color(0.94f, 0.47f, 0.31f);
            Color skyTint = Color.Lerp(nightSky, daySky, daylight);
            skyTint = Color.Lerp(skyTint, sunsetSky, sunset * 0.88f);
            sun.intensity = Mathf.Lerp(0.10f, 1.25f, daylight) * Mathf.Lerp(1f, 0.78f, sunset);
            sun.color = Color.Lerp(new Color(0.30f,0.39f,0.66f), new Color(1f,0.89f,0.73f), daylight);
            sun.color = Color.Lerp(sun.color, new Color(1f, 0.57f, 0.31f), sunset * 0.90f);
            Color ambient = Color.Lerp(new Color(0.095f,0.13f,0.24f), new Color(0.61f,0.58f,0.49f), daylight);
            ambient = Color.Lerp(ambient, new Color(0.70f, 0.42f, 0.30f), sunset * 0.75f);
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientSkyColor = skyTint;
            RenderSettings.ambientEquatorColor = Color.Lerp(ambient, sunsetSky, sunset * 0.34f);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.13f, 0.11f, 0.10f), new Color(0.38f, 0.28f, 0.20f), daylight);
            RenderSettings.fogColor = Color.Lerp(new Color(0.10f,0.15f,0.28f), new Color(0.73f,0.65f,0.52f), daylight);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.88f, 0.51f, 0.39f), sunset * 0.90f);
            Color skyGround = Color.Lerp(new Color(0.13f, 0.15f, 0.22f), new Color(0.58f, 0.50f, 0.39f), daylight);
            skyGround = Color.Lerp(skyGround, new Color(0.78f, 0.40f, 0.27f), sunset * 0.82f);
            UpdateProceduralSky(skyMaterial, skyTint, skyGround, daylight, sunset);
            UpdateProceduralSky(nightSkyMaterial, skyTint, skyGround, daylight, sunset);
        }

        private static void UpdateProceduralSky(Material material, Color skyTint, Color groundColor, float daylight, float sunset)
        {
            if (material == null) return;
            if (material.HasProperty("_SkyTint")) material.SetColor("_SkyTint", skyTint);
            if (material.HasProperty("_GroundColor")) material.SetColor("_GroundColor", groundColor);
            if (material.HasProperty("_Exposure")) material.SetFloat("_Exposure", Mathf.Lerp(0.62f, 1.15f, daylight));
            if (material.HasProperty("_AtmosphereThickness")) material.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.2f, 2.0f, sunset));
            if (material.HasProperty("_SunDisk")) material.SetFloat("_SunDisk", 2f);
            if (material.HasProperty("_SunSize")) material.SetFloat("_SunSize", Mathf.Lerp(0.035f, 0.055f, sunset));
            if (material.HasProperty("_SunSizeConvergence")) material.SetFloat("_SunSizeConvergence", 5f);
        }
    }

    /// <summary>Slow, calm drift for the small group of Bagan festival balloons.</summary>
    public sealed class BaganBalloonDrift : MonoBehaviour
    {
        private Vector3 origin;
        private float speed;
        private float phase;
        private float travelRadius;

        public void Initialize(Vector3 start, float driftSpeed, float offset, float radius)
        {
            origin = start;
            speed = driftSpeed;
            phase = offset;
            travelRadius = Mathf.Max(1f, radius);
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            float zSwing = travelRadius * 0.42f;
            transform.position = origin + new Vector3(
                Mathf.Sin(t) * travelRadius,
                Mathf.Sin(t * 0.65f) * 0.72f,
                Mathf.Cos(t * 0.72f) * zSwing);
            Vector3 travel = new Vector3(
                Mathf.Cos(t) * speed * travelRadius,
                0f,
                -Mathf.Sin(t * 0.72f) * speed * 0.72f * zSwing);
            Quaternion facing = travel.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(travel.normalized, Vector3.up)
                : Quaternion.identity;
            transform.rotation = facing * Quaternion.Euler(
                Mathf.Sin(t * 0.7f) * 1.2f,
                0f,
                Mathf.Cos(t * 0.6f) * 1.0f);
        }
    }
}
