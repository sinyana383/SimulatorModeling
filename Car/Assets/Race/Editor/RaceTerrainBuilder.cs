using System.Collections.Generic;
using Strata;
using Strata.Formats;
using UnityEditor;
using UnityEngine;

namespace SimulationCourse.RaceEditor
{
    /// <summary>
    /// Генерирует пиксельное окружение трассы через API ассета Strata (то же, что делают кисти в Scene view):
    /// создаёт террейн, насыпает холмы (Shape → Hill), поднимает плато со стенами и копает яму (Level),
    /// красит землю (Paint): грунт под дорогами, камень под платформами, пятна мха. Потом Bake → обычный префаб с коллайдерами.
    /// Холмы и плато ставятся только там, где они не задевают дороги.
    /// </summary>
    public static class RaceTerrainBuilder
    {
        public sealed class Footprint
        {
            public List<Vector3> Points;
            public float HalfWidth;
        }

        public static GameObject Build(string name, string folder, int sizeX, int sizeZ,
            List<Footprint> roads, List<Rect> platforms, int seed = 7)
        {
            StrataSessions.Close();
            if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);

            StrataTileSet tiles = BasicProfile.DefaultSet();
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            StrataTerrain.EnsureFolder(parent);
            string data = BasicProfile.CreateTerrain(name, folder, sizeX, sizeZ, tiles);
            StrataTerrain t = StrataSessions.Open(data);
            if (t == null) throw new System.InvalidOperationException("Strata не открыл террейн: " + StrataSessions.Notice);
            StrataMap m = t.map;

            int dirt = Top(tiles, "Dirt"), moss = Top(tiles, "Moss"), rock = Top(tiles, "Rock");

            // Расстояние (по горизонтали) от точки до ближайшей дороги или платформы
            float Clear(float x, float z)
            {
                var p = new Vector2(x, z);
                float best = float.MaxValue;
                foreach (Footprint road in roads)
                    for (int i = 1; i < road.Points.Count; i++)
                    {
                        Vector2 a = new Vector2(road.Points[i - 1].x, road.Points[i - 1].z);
                        Vector2 b = new Vector2(road.Points[i].x, road.Points[i].z);
                        best = Mathf.Min(best, DistToSegment(p, a, b) - road.HalfWidth);
                    }
                foreach (Rect r in platforms)
                {
                    float dx = Mathf.Max(r.xMin - x, 0f, x - r.xMax), dz = Mathf.Max(r.yMin - z, 0f, z - r.yMax);
                    best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
                }
                return best;
            }

            // 1. Холмы: (x, z, радиус, высота)
            Vector4[] hills =
            {
                new Vector4(95, -80, 28, 6), new Vector4(115, 60, 35, 9), new Vector4(95, 155, 30, 7),
                new Vector4(-115, -60, 30, 7), new Vector4(-125, 95, 32, 10), new Vector4(-95, 170, 22, 6),
                new Vector4(40, -165, 22, 4), new Vector4(-60, -150, 20, 5), new Vector4(135, -150, 20, 8),
            };
            foreach (Vector4 h in hills)
            {
                if (Clear(h.x, h.y) - h.z < 6f) continue;
                StrataEdits.Shape(t, CellRect(m, h.x - h.z, h.y - h.z, h.x + h.z, h.y + h.z), ShapeProfile.Hill, h.w, false);
            }

            // 2. Плато со стенами и яма: (xMin, zMin, xMax, zMax), высота
            (Rect area, float height)[] levels =
            {
                (Rect.MinMaxRect(-108, -15, -84, 25), 3f),
                (Rect.MinMaxRect(66, -5, 88, 25), 2f),
                (Rect.MinMaxRect(45, -140, 75, -120), 2f),
                (Rect.MinMaxRect(-50, 140, -30, 160), 4f),
                (Rect.MinMaxRect(-30, -170, -10, -150), 1f),
                (Rect.MinMaxRect(32, -68, 48, -52), -1.5f),
            };
            foreach ((Rect area, float height) in levels)
            {
                if (Clear(area.center.x, area.center.y) - area.size.magnitude * 0.5f < 4f) continue;
                List<int> cells = Cells(m, area);
                StrataEdits.SetLevel(t, cells, height, -1, -1, 0.5f);
                if (height < 0f && rock >= 0) StrataEdits.PaintTop(t, cells, rock);
            }

            // 3. Земля: грунт вдоль дорог, камень под платформами, пятна мха
            if (dirt >= 0)
                foreach (Footprint road in roads)
                    for (int i = 0; i < road.Points.Count; i += 2)
                        StrataEdits.Paint(t, road.Points[i].x, MapZ(road.Points[i].z), road.HalfWidth + 2.5f, 1f, 0.35f, dirt);

            if (rock >= 0)
                foreach (Rect r in platforms)
                    StrataEdits.PaintTop(t, Cells(m, Rect.MinMaxRect(r.xMin - 2, r.yMin - 2, r.xMax + 2, r.yMax + 2)), rock);

            if (moss >= 0)
            {
                var rnd = new System.Random(seed);
                for (int k = 0; k < 60; k++)
                {
                    float x = m.x0 + (float)rnd.NextDouble() * m.w, z = m.z0 + (float)rnd.NextDouble() * m.h;
                    if (Clear(x, z) < 10f) continue;
                    StrataEdits.Paint(t, x, MapZ(z), 3f + (float)rnd.NextDouble() * 5f, 0.85f, 0.25f, moss);
                }
            }

            t.Bake(false);
            GameObject instance = t.instance;
            StrataSessions.Close();
            return instance;
        }

        private static int Top(StrataTileSet tiles, string name) => tiles.tops.FindIndex(x => x && x.name == name);

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        // У Strata строки сетки идут с севера на юг: ось Z карты направлена против мировой Z.
        // Поэтому мировую z переводим в координату карты со знаком минус (террейн отцентрован в нуле).
        private static float MapZ(float worldZ) => -worldZ;

        private static RectInt CellRect(StrataMap m, float x0, float z0, float x1, float z1)
        {
            float mz0 = MapZ(z1), mz1 = MapZ(z0);
            int c0 = Mathf.FloorToInt(x0 - m.x0), r0 = Mathf.FloorToInt(mz0 - m.z0);
            int c1 = Mathf.CeilToInt(x1 - m.x0), r1 = Mathf.CeilToInt(mz1 - m.z0);
            return new RectInt(c0, r0, c1 - c0, r1 - r0);
        }

        private static List<int> Cells(StrataMap m, Rect area)
        {
            var cells = new List<int>();
            RectInt r = CellRect(m, area.xMin, area.yMin, area.xMax, area.yMax);
            for (int row = Mathf.Max(0, r.yMin); row < Mathf.Min(m.h, r.yMax); row++)
                for (int col = Mathf.Max(0, r.xMin); col < Mathf.Min(m.w, r.xMax); col++)
                    cells.Add(m.Index(col, row));
            return cells;
        }
    }
}
