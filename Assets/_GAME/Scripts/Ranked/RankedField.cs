using System;

namespace TowerDefense.Ranked
{
    public static class RankedField
    {
        public const float Width = 1920, Height = 1080;
        public const float Fork = .22f, Merge = .78f, TowerRange = 220f;

        public readonly struct Point
        {
            public readonly float x, y;
            public Point(float x, float y) { this.x = x; this.y = y; }
            public float DistanceSquared(Point other)
            {
                float dx = x - other.x, dy = y - other.y;
                return dx * dx + dy * dy;
            }
        }

        private sealed class Path
        {
            private readonly Point[] points;
            private readonly float[] distances;
            public Path(params Point[] points)
            {
                this.points = points;
                distances = new float[points.Length];
                for (int i = 1; i < points.Length; i++)
                    distances[i] = distances[i - 1] + (float)Math.Sqrt(points[i].DistanceSquared(points[i - 1]));
            }

            public Point At(float fraction)
            {
                float at = Math.Max(0, Math.Min(1, fraction)) * distances[distances.Length - 1];
                int end = 1;
                while (end < distances.Length - 1 && distances[end] < at) end++;
                float blend = (at - distances[end - 1]) / (distances[end] - distances[end - 1]);
                Point a = points[end - 1], b = points[end];
                return new Point(a.x + (b.x - a.x) * blend, a.y + (b.y - a.y) * blend);
            }
        }

        private static readonly Path Entrance = new Path(new Point(195, 546), new Point(280, 546), new Point(365, 546));
        private static readonly Path[] Branches =
        {
            new Path(new Point(365, 546), new Point(414, 450), new Point(498, 345), new Point(611, 307), new Point(733, 323), new Point(843, 370), new Point(960, 378), new Point(1077, 370), new Point(1187, 323), new Point(1309, 307), new Point(1422, 345), new Point(1506, 450), new Point(1555, 546)),
            new Path(new Point(365, 546), new Point(430, 635), new Point(514, 730), new Point(611, 768), new Point(745, 745), new Point(850, 683), new Point(960, 681), new Point(1070, 683), new Point(1175, 745), new Point(1309, 768), new Point(1406, 730), new Point(1490, 635), new Point(1555, 546))
        };
        private static readonly Point[] Plots = { new Point(450, 300), new Point(650, 454), new Point(827, 241), new Point(427, 747), new Point(645, 627), new Point(827, 814) };

        public static int PlotCount => Plots.Length;
        public static Point Mirror(Point point) => new Point(Width - point.x, point.y);
        public static Point Plot(int slot, int side) => side == 0 ? Plots[slot] : Mirror(Plots[slot]);
        public static Point Base(int side) => Position(side, 0, 0);

        public static Point Position(int attacker, int lane, float progress)
        {
            Point point;
            if (progress <= Fork) point = Entrance.At(progress / Fork);
            else if (progress < Merge) point = Branches[lane].At((progress - Fork) / (Merge - Fork));
            else point = Mirror(Entrance.At((1 - progress) / Fork));
            return attacker == 0 ? point : Mirror(point);
        }
    }
}
