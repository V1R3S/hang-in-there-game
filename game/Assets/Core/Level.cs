using System;
using System.Collections.Generic;
using System.Globalization;

namespace Slap
{
    public enum Kind : byte { Wall, Block, Calm, Bomb, Rock }

    /// A solid box in the level. x0,y0 = bottom left, x1,y1 = top right, in u.
    public struct Box
    {
        public float x0, y0, x1, y1;
        public Kind kind;
        public byte section;                      // the zone it is in: 1 spikes, 2 bombs, 3 fire
        public bool practice;                     // only there in the practice room of the main menu
        public float W => x1 - x0;
        public float H => y1 - y0;
        public float CX => (x0 + x1) * 0.5f;
    }

    public struct Drop
    {
        public float time;                        // when it starts to fall (the marker blinks before that)
        public float x;                           // centre of the column
        public bool rock;
    }

    /// Reads level.txt. y = 0 is the line of section 1, up is positive.
    public class Level
    {
        public const float Tile = 8f;
        public const int Columns = 22;
        public const float Width = Columns * Tile;
        public const float Inner0 = Tile, Inner1 = Width - Tile;
        public const float Slab = 4f;             // a ledge of one row is only this thick
        const int GroundRows = 0;
        const int WallChunk = 10;                 // outer walls are cut into pieces of 10 tiles

        public Box[] boxes;
        public Drop[] drops;
        public float dropLoop = 8f;
        public int stages;                        // how many stretches the level has. Each one ends at a line that gives +10 seconds
        public float[] lineY;                     // lineY[1..stages] = bottom of a stretch, lineY[stages + 1] = the goal
        public int[] zone;                        // zone[1..stages]: 1 spikes, 2 bombs, 3 fire
        public int[] startBox;
        public float bottomY, topY;
        public float TotalHeight => lineY[stages + 1];
        public float GoalY => lineY[stages + 1];

        public static Level Parse(string text)
        {
            var L = new Level();
            var rows = new List<string>();
            var room = new List<string>(); bool inRoom = false;
            var marks = new List<int[]>();            // { rows above it, zone that starts here or 0 }, from the top down
            var drops = new List<Drop>();
            int n = 0;
            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                n++;
                string s = raw.TrimEnd();
                if (s.Length == 0 || s[0] == ';') continue;
                if (s[0] == '@')
                {
                    string[] w = s.Substring(1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (w[0] == "goal") marks.Add(new[] { rows.Count, -1 });
                    else if (w[0] == "line") marks.Add(new[] { rows.Count, w.Length > 1 ? int.Parse(w[1]) : 0 });
                    else if (w[0] == "practice") inRoom = true;
                    else if (w[0] == "loop") L.dropLoop = F(w[1]);
                    else if (w[0] == "fire" || w[0] == "rock")
                        drops.Add(new Drop { time = F(w[1]), x = (F(w[2]) + 0.5f) * Tile, rock = w[0] == "rock" });
                    else throw new FormatException($"level.txt line {n}: unknown word @{w[0]}");
                    continue;
                }
                if (inRoom) { if (s.Length != Columns) throw new FormatException($"level.txt line {n}: a row of the practice room must have {Columns} characters"); room.Add(s); continue; }
                if (s.Length != Columns) throw new FormatException($"level.txt line {n}: {s.Length} characters, must be {Columns}: '{s}'");
                rows.Add(s);
            }
            if (marks.Count < 2 || marks[0][1] != -1) throw new FormatException("level.txt: it must begin with @goal and have at least one @line");
            marks.Reverse();                          // now from the bottom up: line 1, line 2, ..., goal
            int S = L.stages = marks.Count - 1;
            L.lineY = new float[S + 2]; L.zone = new int[S + 2]; L.startBox = new int[S + 1];
            int zero = marks[0][0];
            float Y(int row) => (zero - row) * Tile;  // y of the top of a row
            for (int i = 0, z = 1; i <= S; i++)
            {
                L.lineY[i + 1] = Y(marks[i][0]);
                if (marks[i][1] > 0) z = marks[i][1];
                L.zone[i + 1] = z;
            }
            L.topY = Y(0);
            L.bottomY = Y(rows.Count);

            var boxes = new List<Box>();
            int R = rows.Count;
            var done = new bool[R, Columns];
            for (int r = 0; r < R; r++)
                for (int c = 0; c < Columns; c++)
                {
                    char ch = rows[r][c];
                    if (done[r, c] || ch == '.' || ch == '|') continue;
                    int c1 = c, r1 = r;
                    while (c1 + 1 < Columns && rows[r][c1 + 1] == ch && !done[r, c1 + 1]) c1++;
                    bool same = true;
                    while (same && r1 + 1 < R)
                    {
                        for (int k = c; k <= c1; k++) if (rows[r1 + 1][k] != ch) same = false;
                        if (same) r1++;
                    }
                    for (int a = r; a <= r1; a++) for (int b = c; b <= c1; b++) done[a, b] = true;
                    Kind kind = ch == '=' ? Kind.Block : ch == '-' ? Kind.Calm : ch == 'B' ? Kind.Bomb
                        : throw new FormatException($"level.txt: unknown sign '{ch}'");
                    var box = new Box { x0 = c * Tile, x1 = (c1 + 1) * Tile, y1 = Y(r), y0 = Y(r1 + 1), kind = kind };
                    if (r1 == r && R - r > GroundRows) box.y0 = box.y1 - Slab;          // one row high = a thin ledge
                    box.section = (byte)L.SectionAt(box.y1 - 1f);
                    boxes.Add(box);
                }
            boxes.Sort((a, b) => a.y1 != b.y1 ? a.y1.CompareTo(b.y1) : a.x0.CompareTo(b.x0));
            // start platforms: the box whose top lies exactly on the line
            for (int s = 1; s <= S; s++)
            {
                L.startBox[s] = -1;
                for (int i = 0; i < boxes.Count; i++)
                    if (Math.Abs(boxes[i].y1 - L.lineY[s]) < 0.1f && (L.startBox[s] < 0 || boxes[i].W > boxes[L.startBox[s]].W))
                        L.startBox[s] = i;
                if (L.startBox[s] < 0) throw new FormatException($"level.txt: line {s} (counted from the bottom) needs a platform directly under it");
                var b = boxes[L.startBox[s]]; b.section = (byte)L.zone[s]; boxes[L.startBox[s]] = b;
            }
            // outer walls, always there
            for (float y = L.bottomY; y < L.topY + 400f; y += WallChunk * Tile)
                for (int side = 0; side < 2; side++)
                    boxes.Add(new Box
                    {
                        x0 = side == 0 ? 0 : Inner1, x1 = side == 0 ? Inner0 : Width, y0 = y, y1 = y + WallChunk * Tile,
                        kind = Kind.Wall, section = (byte)L.SectionAt(y + WallChunk * Tile * 0.5f)
                    });
            // the practice room: the same signs, its lowest row stands on the floor. These boxes are only there in the main menu
            for (int r = 0; r < room.Count; r++)
                for (int c = 0; c < Columns; c++)
                {
                    char ch = room[r][c]; if (ch == '.' || ch == '|' || ch == ' ') continue;
                    int c1 = c, r1 = r; while (c1 + 1 < Columns && room[r][c1 + 1] == ch) c1++;
                    bool same = true; while (same && r1 + 1 < room.Count) { for (int k = c; k <= c1; k++) if (room[r1 + 1][k] != ch) same = false; if (same) r1++; }
                    var cut = new System.Text.StringBuilder(); for (int q = r; q <= r1; q++) { cut.Clear(); cut.Append(room[q]); for (int k = c; k <= c1; k++) cut[k] = '.'; room[q] = cut.ToString(); }
                    float top = (room.Count - r) * Tile, low = (room.Count - r1 - 1) * Tile;
                    boxes.Add(new Box { x0 = c * Tile, x1 = (c1 + 1) * Tile, y1 = top, y0 = r1 == r ? top - Slab : low, kind = ch == '=' ? Kind.Block : ch == '-' ? Kind.Calm : ch == 'B' ? Kind.Bomb : throw new FormatException($"level.txt: unknown sign '{ch}' in the practice room"), section = 1, practice = true });
                }
            L.boxes = boxes.ToArray();
            drops.Sort((a, b) => a.time.CompareTo(b.time));
            L.drops = drops.ToArray();
            return L;
        }

        /// the stretch at this height, 1..stages
        public int StageAt(float y) { int s = 1; while (s < stages && y >= lineY[s + 1]) s++; return s; }
        /// the zone at this height: 1 spikes, 2 bombs, 3 fire
        public int SectionAt(float y) => zone[StageAt(y)];

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
