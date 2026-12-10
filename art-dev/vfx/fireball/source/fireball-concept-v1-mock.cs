// ESTUDO - Bola de Fogo VFX, conceito v1 (Gate 1). Nao e asset de producao.
// Gera uma prancha estatica com as quatro partes (carga, soltura, voo, impacto)
// sobre o piso do prototipo, em escala de jogo, ampliada x3 e em pixels nativos.
// C# 5 (Add-Type do PowerShell 5.1). Executar via fireball-concept-v1-mock.ps1.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

public class Img
{
    public int W, H; public float[] P;
    public Img(int w, int h) { W = w; H = h; P = new float[w * h * 4]; }
    public static Img Load(string path) { using (var b = new Bitmap(path)) return From(b, 0, 0, b.Width, b.Height); }
    public static Img From(Bitmap b, int x0, int y0, int w, int h)
    {
        var img = new Img(w, h);
        var bd = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int[] raw = new int[b.Width * b.Height]; Marshal.Copy(bd.Scan0, raw, 0, raw.Length); b.UnlockBits(bd);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int c = raw[(y + y0) * b.Width + x + x0]; int i = (y * w + x) * 4;
            img.P[i] = ((c >> 16) & 255) / 255f; img.P[i + 1] = ((c >> 8) & 255) / 255f; img.P[i + 2] = (c & 255) / 255f; img.P[i + 3] = ((c >> 24) & 255) / 255f;
        }
        return img;
    }
    public Img Crop(int x0, int y0, int w, int h)
    {
        var o = new Img(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) for (int k = 0; k < 4; k++) o.P[(y * w + x) * 4 + k] = P[((y + y0) * W + x + x0) * 4 + k];
        return o;
    }
    public void Set(int x, int y, Color c, float a)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        int i = (y * W + x) * 4; P[i] = c.R / 255f; P[i + 1] = c.G / 255f; P[i + 2] = c.B / 255f; P[i + 3] = a;
    }
    public void Fill(Color c) { for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Set(x, y, c, 1); }
    public void FillRect(int x0, int y0, int w, int h, Color c) { for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) Set(x, y, c, 1); }
    public Img Tint(float r, float g, float b)
    {
        var o = new Img(W, H); Array.Copy(P, o.P, P.Length);
        for (int i = 0; i < P.Length; i += 4) { o.P[i] = Math.Min(1, P[i] * r); o.P[i + 1] = Math.Min(1, P[i + 1] * g); o.P[i + 2] = Math.Min(1, P[i + 2] * b); }
        return o;
    }
    public Bitmap ToBitmap()
    {
        var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        var bd = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        int[] raw = new int[W * H];
        for (int i = 0; i < W * H; i++)
        {
            int r = (int)Math.Round(P[i * 4] * 255), g = (int)Math.Round(P[i * 4 + 1] * 255), bl = (int)Math.Round(P[i * 4 + 2] * 255), a = (int)Math.Round(P[i * 4 + 3] * 255);
            raw[i] = (a << 24) | (r << 16) | (g << 8) | bl;
        }
        Marshal.Copy(raw, 0, bd.Scan0, raw.Length); b.UnlockBits(bd); return b;
    }
    // mode 0 = normal (alfa), 1 = aditivo. Amostragem nearest pelo centro do pixel de destino.
    public void Blit(Img s, float dx, float dy, float scale, int mode, float am)
    {
        int x0 = Math.Max(0, (int)Math.Floor(dx)), y0 = Math.Max(0, (int)Math.Floor(dy));
        int x1 = Math.Min(W, (int)Math.Ceiling(dx + s.W * scale)), y1 = Math.Min(H, (int)Math.Ceiling(dy + s.H * scale));
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
        {
            int sx = (int)Math.Floor((x + 0.5f - dx) / scale), sy = (int)Math.Floor((y + 0.5f - dy) / scale);
            if (sx < 0 || sy < 0 || sx >= s.W || sy >= s.H) continue;
            int si = (sy * s.W + sx) * 4, di = (y * W + x) * 4; float a = s.P[si + 3] * am; if (a <= 0) continue;
            for (int k = 0; k < 3; k++)
                P[di + k] = mode == 1 ? Math.Min(1, P[di + k] + s.P[si + k] * a) : P[di + k] * (1 - a) + s.P[si + k] * a;
            P[di + 3] = Math.Min(1, P[di + 3] + a * (1 - P[di + 3]));
        }
    }
    public Img Scale(int f) { var o = new Img(W * f, H * f); o.Blit(this, 0, 0, f, 0, 1); return o; }
}

public class Sprite
{
    public Img Body, Glow; public int Cx, Cy;
    public Sprite(int w, int h, int cx, int cy) { Body = new Img(w, h); Glow = new Img(w, h); Cx = cx; Cy = cy; }
}

public delegate float F2(float x, float y);

public static class FireballMock
{
    static Color Hx(string h) { return ColorTranslator.FromHtml("#" + h); }
    // Rampa de chama amostrada do Master fire-mage-master-v1 (pixels opacos).
    static readonly Color W = Hx("FFF2A1"), Y = Hx("FFCD44"), O = Hx("FF9C29"), R = Hx("FA6724"), D = Hx("CC4129"),
        K = Hx("76282B"), S = Hx("613831"), S2 = Hx("624043"), SH = Hx("201A26");
    const float N = 1.25f; // 64 nativo -> 80 unidades locais (SpriteSize)

    static F2 Ell(float rx, float ry) { return (x, y) => (float)Math.Sqrt(x * x / (rx * rx) + y * y / (ry * ry)); }
    static F2 Star(float rx, float ry, float p) { return (x, y) => (float)Math.Pow(Math.Pow(Math.Abs(x) / rx, p) + Math.Pow(Math.Abs(y) / ry, p), 1 / p); }
    static void Field(Img img, float cx, float cy, F2 f, float[] thr, Color[] cols, float[] al)
    {
        for (int y = 0; y < img.H; y++) for (int x = 0; x < img.W; x++)
        {
            float v = f(x + .5f - cx, y + .5f - cy);
            for (int k = 0; k < thr.Length; k++) if (v <= thr[k]) { if (al[k] > 0) img.Set(x, y, cols[k], al[k]); break; }
        }
    }
    static void Grid(Img img, int ox, int oy, string[] rows)
    {
        for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length; x++)
        {
            char c = rows[y][x]; Color col;
            switch (c) { case 'W': col = W; break; case 'Y': col = Y; break; case 'O': col = O; break; case 'R': col = R; break; case 'D': col = D; break; case 'K': col = K; break; default: continue; }
            img.Set(ox + x, oy + y, col, 1);
        }
    }

    // ---------- CARGA: halo aditivo em volta da chama do sprite + fagulhas convergentes ----------
    public static Sprite Charge(int st, bool b, bool red)
    {
        var sp = new Sprite(15, 15, 7, 7);
        float r = red ? 5f : new float[] { 3.5f, 5f, 6.5f }[st] - (b ? 0.7f : 0f);
        float ga = red ? 0.8f : 1f;
        Field(sp.Glow, 7.5f, 7.5f, Ell(r, r), new float[] { .45f, 1f }, new Color[] { Y, R }, new float[] { .4f * ga, .28f * ga });
        if (red) return sp;
        if (st == 2) for (int k = 0; k < 4; k++)
            {
                double a = k * Math.PI / 2 + Math.PI / 4 + (b ? .4 : 0);
                sp.Body.Set((int)Math.Floor(7.5 + Math.Cos(a) * 5), (int)Math.Floor(7.5 + Math.Sin(a) * 5), R, 1);
            }
        int n = st + 2;
        for (int i = 0; i < n; i++)
        {
            double a = i * 2 * Math.PI / n + .3 + (b ? .5 : 0), d = 6.2 - st * .6;
            sp.Body.Set((int)Math.Floor(7.5 + Math.Cos(a) * (d + 1)), (int)Math.Floor(7.5 + Math.Sin(a) * (d + 1)), O, 1);
            sp.Body.Set((int)Math.Floor(7.5 + Math.Cos(a) * d), (int)Math.Floor(7.5 + Math.Sin(a) * d), Y, 1);
        }
        return sp;
    }

    // ---------- SOLTURA: estrela de 4 pontas (pico) e anel partido (decay) ----------
    public static Sprite Flash(int f, bool red)
    {
        var sp = new Sprite(19, 15, 9, 7);
        if (red) { Field(sp.Glow, 9.5f, 7.5f, Ell(4.5f, 4.5f), new float[] { 1 }, new Color[] { Y }, new float[] { .3f }); return sp; }
        if (f == 0)
        {
            Field(sp.Glow, 9.5f, 7.5f, Ell(7.5f, 5.5f), new float[] { .6f, 1 }, new Color[] { Y, O }, new float[] { .3f, .15f });
            Field(sp.Body, 9.5f, 7.5f, Star(9, 6.5f, .55f), new float[] { .28f, .55f, 1 }, new Color[] { W, Y, O }, new float[] { 1, 1, 1 });
        }
        else
        {
            Field(sp.Glow, 9.5f, 7.5f, Ell(9.5f, 7.5f), new float[] { 1 }, new Color[] { R }, new float[] { .15f });
            var e = Ell(8.5f, 6.5f);
            for (int y = 0; y < 15; y++) for (int x = 0; x < 19; x++)
                {
                    float dx = x + .5f - 9.5f, dy = y + .5f - 7.5f, v = e(dx, dy);
                    if (v >= .82f && v <= 1f && Math.Cos(8 * Math.Atan2(dy, dx)) > -.2) sp.Body.Set(x, y, R, 1);
                    else if (v < .18f) sp.Body.Set(x, y, O, 1);
                }
        }
        return sp;
    }

    // ---------- VOO: cabeca redonda (nao rotaciona), contorno escuro seletivo embaixo ----------
    static readonly string[][] HeadGrids = {
        new[]{"..RRRRR..",".ROOYOOR.","ROYYWYYOR","ROYWWWYOR","ROYYWYYOR","DROOYOORD",".DRROORD.","..KDDDK..","...KKK..."},
        new[]{"..RRORR..",".ROYYYOR.","ROYWWYYOR","ROYWWWYOR","ROOYWYYOR","DROOYYORD",".DRROORD.","..KDDDK..","...KKK..."},
        new[]{"...RRRR..",".RROYOOR.","ROYYWYYOR","ROYWWWWOR","ROYYWYOOR","DROYYOORD",".DRORORD.","..KDDDK..","...KKK..."} };
    public static Sprite Head(int f, bool red)
    {
        var sp = new Sprite(13, 13, 6, 6);
        Field(sp.Glow, 6.5f, 6.5f, Ell(6.5f, 6.5f), new float[] { .7f, 1 }, new Color[] { O, R }, new float[] { red ? .22f : .3f, red ? .12f : .18f });
        Grid(sp.Body, 2, 2, HeadGrids[red ? 0 : f]);
        return sp;
    }

    // ---------- IMPACTO: pico no quadro 0, decay rapido ----------
    public static Sprite Impact(int f, bool red)
    {
        var sp = new Sprite(31, 23, 15, 11); float cx = 15.5f, cy = 11.5f;
        if (f == 0)
        {
            Field(sp.Glow, cx, cy, Ell(13, 9.5f), new float[] { .6f, 1 }, new Color[] { Y, O }, new float[] { red ? .18f : .3f, red ? 0f : .15f });
            var st = Star(10, 7.5f, .75f);
            for (int y = 0; y < 23; y++) for (int x = 0; x < 31; x++)
                {
                    float dx = x + .5f - cx, dy = y + .5f - cy, v = st(dx, dy);
                    Color c; if (v <= .35f) c = W; else if (v <= .6f) c = Y; else if (v <= .85f) c = O; else if (v <= 1f) c = R; else if (v <= 1.13f && dy > 0) c = K; else continue;
                    sp.Body.Set(x, y, c, 1);
                }
        }
        else if (f == 1)
        {
            Field(sp.Glow, cx, cy, Ell(13, 9.5f), new float[] { .6f, 1 }, new Color[] { Y, O }, new float[] { .18f, .08f });
            var e = Ell(12, 9);
            for (int y = 0; y < 23; y++) for (int x = 0; x < 31; x++)
                {
                    float dx = x + .5f - cx, dy = y + .5f - cy, v = e(dx, dy);
                    bool open = Math.Cos(6 * Math.Atan2(dy, dx) + .3) > -.35;
                    if (v < .25f) sp.Body.Set(x, y, O, 1);
                    else if (open && v >= .6f && v <= 1f) sp.Body.Set(x, y, v < .8f ? Y : R, 1);
                    else if (open && v > 1f && v <= 1.1f && dy > 0) sp.Body.Set(x, y, K, 1);
                }
        }
        else if (f == 2)
        {
            Field(sp.Glow, cx, cy, Ell(14, 10), new float[] { 1 }, new Color[] { O }, new float[] { .12f });
            var e = Ell(14, 10.5f);
            for (int y = 0; y < 23; y++) for (int x = 0; x < 31; x++)
                {
                    float dx = x + .5f - cx, dy = y + .5f - cy, v = e(dx, dy);
                    if (v >= .75f && v <= 1f && Math.Cos(5 * Math.Atan2(dy, dx)) > .35) sp.Body.Set(x, y, v < .88f ? O : D, 1);
                }
            Puff(sp.Body, cx - 4, cy - 5, 3, S, .7f); Puff(sp.Body, cx + 3, cy - 6, 2.5f, S, .7f);
            sp.Body.Set(15 - 7, 11 - 9, Y, 1); sp.Body.Set(15 + 6, 11 - 10, O, 1); sp.Body.Set(15 + 1, 0, Y, 1);
        }
        else
        {
            Puff(sp.Body, cx - 3, cy - 8, 2.5f, S2, .45f); Puff(sp.Body, cx + 3, cy - 9, 2f, S2, .45f);
            sp.Body.Set(15 - 6, 1, R, 1); sp.Body.Set(15 + 5, 0, O, 1); sp.Body.Set(15, 2, D, 1);
        }
        return sp;
    }
    static void Puff(Img img, float cx, float cy, float r, Color c, float a)
    {
        for (int y = 0; y < img.H; y++) for (int x = 0; x < img.W; x++)
            { float dx = x + .5f - cx, dy = y + .5f - cy; if (dx * dx + dy * dy <= r * r) img.Set(x, y, c, a); }
    }
    // Anel no plano do tabuleiro (proporcao 2,1:1 do losango 144 x 68), sob as criaturas.
    public static Sprite GroundRing(int f)
    {
        var sp = new Sprite(57, 27, 28, 13);
        float rx = new float[] { 20, 23, 26 }[f], ry = rx / 2.1f, a = new float[] { .6f, .35f, .18f }[f];
        var e = Ell(rx, ry);
        for (int y = 0; y < 27; y++) for (int x = 0; x < 57; x++)
            {
                float v = e(x + .5f - 28.5f, y + .5f - 13.5f);
                if (v >= .9f && v <= 1f) sp.Glow.Set(x, y, R, a); else if (v < .9f && v > .6f && f == 0) sp.Glow.Set(x, y, O, .12f);
            }
        return sp;
    }

    // ---------- Composicao ----------
    static Img floor, atlas; static Img[] mage = new Img[10];
    static Img Tile(int row, int col) { return floor.Crop(col * 144, row * 84, 144, 84); }
    const int PW = 290, PH = 230;

    static void DrawTiles(Img c, PointF anchor, float splitX, PointF ornamentAt)
    {
        var list = new List<KeyValuePair<int, PointF>>();
        for (int i = -5; i <= 5; i++) for (int j = -5; j <= 5; j++)
                list.Add(new KeyValuePair<int, PointF>(i + j, new PointF(anchor.X + (i - j) * 72, anchor.Y + (i + j) * 34)));
        list.Sort((a, b) => a.Key.CompareTo(b.Key));
        foreach (var kv in list)
        {
            var p = kv.Value; if (p.X < -80 || p.X > PW + 80 || p.Y < -60 || p.Y > PH + 60) continue;
            int row = p.X < splitX ? 0 : 1;
            int col = (Math.Abs(p.X - ornamentAt.X) < 1 && Math.Abs(p.Y - ornamentAt.Y) < 1) ? 1 : 0;
            c.Blit(Tile(row, col), p.X - 72, p.Y - 34, 1, 0, 1);
        }
    }
    static void Shadow(Img c, PointF p, float rx, float ry, Color col, float a)
    {
        for (int y = (int)(p.Y - ry - 1); y <= p.Y + ry + 1; y++) for (int x = (int)(p.X - rx - 1); x <= p.X + rx + 1; x++)
            { float dx = (x + .5f - p.X) / rx, dy = (y + .5f - p.Y) / ry; if (dx * dx + dy * dy <= 1 && x >= 0 && y >= 0 && x < c.W && y < c.H) { var t = new Img(1, 1); t.Set(0, 0, col, a); c.Blit(t, x, y, 1, 0, 1); } }
    }
    static void Bar(Img c, PointF p, bool enemy, float frac)
    {
        int x = (int)Math.Round(p.X - 24), y = (int)Math.Round(p.Y - 82);
        c.FillRect(x, y, 48, 8, Hx("0D1020")); c.FillRect(x + 2, y + 2, 44, 4, Hx(enemy ? "502B39" : "273E44"));
        c.FillRect(x + 2, y + 2, (int)Math.Max(1, Math.Round(44 * frac)), 4, Hx(enemy ? "FF655E" : "7BD6B2"));
        if (enemy) for (int dy = -4; dy <= 4; dy++) for (int dx = -3; dx <= 3; dx++) if (Math.Abs(dx) / 3f + Math.Abs(dy) / 4f <= 1) c.Set(x - 4 + dx, y + 4 + dy, Hx("FF8272"), 1);
    }
    static PointF Grid0(PointF p) { return new PointF(p.X - 40, p.Y - 75); } // origem da grade nativa do sprite (pivo 32,60)
    static void Put(Img c, Sprite s, PointF g, float nx, float ny, float am)
    {
        int ix = (int)Math.Round(nx), iy = (int)Math.Round(ny);
        float lx = g.X + (ix - s.Cx) * N, ly = g.Y + (iy - s.Cy) * N;
        c.Blit(s.Glow, lx, ly, N, 1, am); c.Blit(s.Body, lx, ly, N, 0, am);
    }
    static void Piece(Img c, PointF p, Img sprite) { Shadow(c, p, 23, 23 * .31f, Hx("252736"), 1); c.Blit(sprite, p.X - 40, p.Y - 75, N, 0, 1); }

    // kind 1..4; devolve centro do efeito (local) para o recorte ampliado
    static Img Panel(int kind, bool red, out PointF fx)
    {
        var c = new Img(PW, PH); c.Fill(Hx("121827"));
        fx = new PointF(0, 0);
        if (kind == 1 || kind == 2)
        {
            var p = new PointF(120, 160); DrawTiles(c, p, 9999, new PointF(-999, 0));
            var g = Grid0(p);
            Piece(c, p, mage[kind == 1 ? 4 : 5]);
            if (kind == 1) { Put(c, Charge(2, false, red), g, 44, 13, 1); fx = new PointF(g.X + 44 * N, g.Y + 13 * N); }
            else { Put(c, Flash(0, red), g, 58, 18, 1); fx = new PointF(g.X + 58 * N, g.Y + 18 * N); }
            Bar(c, p, false, 1);
        }
        else if (kind == 3)
        {
            PointF pm = new PointF(65, 160), pt = new PointF(209, 160); DrawTiles(c, pm, 137, new PointF(-999, 0));
            PointF gm = Grid0(pm), gt = Grid0(pt);
            PointF rel = new PointF(gm.X + 58 * N, gm.Y + 18 * N), hit = new PointF(gt.X + 32 * N, gt.Y + 38 * N);
            float t = .55f; PointF head = new PointF(rel.X + (hit.X - rel.X) * t, rel.Y + (hit.Y - rel.Y) * t);
            PointF gp = new PointF(pm.X + (pt.X - pm.X) * t, pm.Y + (pt.Y - pm.Y) * t);
            var sh = new Sprite(11, 5, 5, 2); Field(sh.Body, 5.5f, 2.5f, Ell(4.5f, 1.6f), new float[] { 1 }, new Color[] { SH }, new float[] { .4f });
            Put(c, sh, gm, (gp.X - gm.X) / N, (gp.Y - gm.Y) / N, 1);
            Piece(c, pm, mage[7]); Piece(c, pt, atlas.Crop(2 * 64, 0, 64, 64));
            // rastro procedural na grade nativa do conjurador
            float hx = (head.X - gm.X) / N, hy = (head.Y - gm.Y) / N, dx = hit.X - rel.X, dy = hit.Y - rel.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            dx /= len; dy /= len;
            float tl = Math.Min(red ? 6 : 18, (float)Math.Sqrt((head.X - rel.X) * (head.X - rel.X) + (head.Y - rel.Y) * (head.Y - rel.Y)) / N);
            var add = new Img(PW, PH); var smoke = new Img(PW, PH); var emb = new Img(PW, PH); int ox = 40, oy = 80; // margem para indices negativos
            for (float s = tl; s >= 0; s -= .5f)
            {
                float u = s / tl, r = 2.6f + (.6f - 2.6f) * u, px = hx - dx * s, py = hy - dy * s;
                Color col = u < .3f ? Y : u < .55f ? O : u < .8f ? R : D;
                for (int yy = (int)(py - r - 1); yy <= py + r + 1; yy++) for (int xx = (int)(px - r - 1); xx <= px + r + 1; xx++)
                    {
                        float ex = xx + .5f - px, ey = yy + .5f - py; if (ex * ex + ey * ey > r * r) continue;
                        if (col == D) smoke.Set(xx + ox, yy + oy, D, .45f); else add.Set(xx + ox, yy + oy, col, .6f + (.3f - .6f) * u);
                    }
            }
            if (!red)
            {
                float[] us = { .45f, .7f, .9f }; Color[] ec = { O, R, D };
                for (int k = 0; k < 3; k++)
                {
                    float s = us[k] * tl, side = k % 2 == 0 ? 1 : -1, off = (2.6f + (.6f - 2.6f) * us[k]) + 1.5f;
                    emb.Set((int)Math.Floor(hx - dx * s - dy * off * side) + ox, (int)Math.Floor(hy - dy * s + dx * off * side) + oy, ec[k], 1);
                }
            }
            float bx = gm.X - ox * N, by = gm.Y - oy * N;
            c.Blit(smoke, bx, by, N, 0, 1); c.Blit(add, bx, by, N, 1, 1); c.Blit(emb, bx, by, N, 0, 1);
            Put(c, Head(0, red), gm, hx, hy, 1);
            fx = head;
            Bar(c, pm, false, 1); Bar(c, pt, true, 1);
        }
        else
        {
            var pt = new PointF(150, 160); DrawTiles(c, pt, -9999, pt);
            var gt = Grid0(pt);
            if (!red) Put(c, GroundRing(0), gt, 32, 60, 1);
            Piece(c, pt, atlas.Crop(2 * 64, 0, 64, 64).Tint(1.45f, 1.32f, 1.21f)); // HitFlash procedural ja existente
            Put(c, Impact(0, red), gt, 32, 38, 1); fx = new PointF(gt.X + 32 * N, gt.Y + 38 * N);
            Bar(c, pt, true, .62f);
        }
        return c;
    }

    public static void Run(string root, string outPath)
    {
        floor = Img.Load(root + "/art/prototype/floor-tiles.png");
        atlas = Img.Load(root + "/art/prototype/creature-atlas.png");
        for (int i = 0; i < 10; i++) mage[i] = Img.Load(root + "/art/characters/fire-mage/special-attack/frames/" + i.ToString("00") + ".png");

        const int BW = 1300, BH = 1080; var board = new Img(BW, BH); board.Fill(Hx("121827"));
        int x0 = (BW - (4 * PW + 3 * 16)) / 2;
        var centers = new PointF[4]; var panelsA = new Img[4];
        for (int k = 0; k < 4; k++)
        {
            PointF f; panelsA[k] = Panel(k + 1, false, out f); centers[k] = f;
            board.Blit(panelsA[k], x0 + k * (PW + 16), 84, 1, 0, 1);
            PointF f2; board.Blit(Panel(k + 1, true, out f2), x0 + k * (PW + 16), 350, 1, 0, 1);
        }
        // x3: recortes 96 x 64 da linha A
        for (int k = 0; k < 4; k++)
        {
            int cx = (int)Math.Round(centers[k].X) - 48, cy = (int)Math.Round(centers[k].Y) - 32;
            cx = Math.Max(0, Math.Min(PW - 96, cx)); cy = Math.Max(0, Math.Min(PH - 64, cy));
            board.Blit(panelsA[k].Crop(cx, cy, 96, 64).Scale(3), x0 + k * (PW + 16) + 1, 618, 1, 0, 1);
        }
        // pixels nativos: x1 e x3 sobre cor de piso
        var frames = new List<Sprite>(); var names = new List<string>();
        for (int st = 0; st < 3; st++) for (int b = 0; b < 2; b++) { frames.Add(Charge(st, b == 1, false)); names.Add("C" + st + (b == 0 ? "a" : "b")); }
        for (int f = 0; f < 2; f++) { frames.Add(Flash(f, false)); names.Add("S" + f); }
        for (int f = 0; f < 3; f++) { frames.Add(Head(f, false)); names.Add("V" + f); }
        for (int f = 0; f < 4; f++) { frames.Add(Impact(f, false)); names.Add("I" + f); }
        int total = 0; foreach (var s in frames) total += s.Body.W + 6;
        var strip = new Img(total + 6, 31); strip.Fill(Hx("2E4B55"));
        int sxp = 6; var xs = new List<int>();
        foreach (var s in frames) { xs.Add(sxp); int y = (31 - s.Body.H) / 2; strip.Blit(s.Glow, sxp, y, 1, 1, 1); strip.Blit(s.Body, sxp, y, 1, 0, 1); sxp += s.Body.W + 6; }
        int stripX = (BW - strip.W * 3) / 2;
        board.Blit(strip, stripX, 848, 1, 0, 1);
        board.Blit(strip.Scale(3), stripX, 888, 1, 0, 1);

        using (var bmp = board.ToBitmap())
        using (var g = Graphics.FromImage(bmp))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var ivory = new SolidBrush(Hx("F1EEE3")); var warn = new SolidBrush(Hx("FF9C29")); var dim = new SolidBrush(Hx("9C7570"));
            var fT = new Font("Georgia", 17, FontStyle.Bold); var fL = new Font("Segoe UI", 11, FontStyle.Bold); var fS = new Font("Segoe UI", 9);
            g.DrawString("ESTUDO — Bola de Fogo (Mago de Fogo) — VFX conceito v1 para Gate 1", fT, ivory, 20, 10);
            g.DrawString("NÃO É ASSET DE PRODUÇÃO · formas e cores provisórias · tempo de voo e alcance são parâmetros (game-designer)", fS, warn, 22, 40);
            string[] titles = { "1 carga · quadro 04 do clipe (430–480 ms)", "2 soltura · 480 ms, quadro 05, pico", "3 voo · posição 55% (ilustrativa)", "4 impacto · quadro 0 (pico), acerto real" };
            g.DrawString("A · escala de jogo (1 unidade local = 1 px; sprite 64 nativo desenhado em 80)", fL, ivory, x0, 60);
            g.DrawString("B · variante de movimento reduzido (mesma escala)", fL, ivory, x0, 326);
            g.DrawString("C · recortes da linha A ampliados x3", fL, ivory, x0, 594);
            g.DrawString("D · quadros VFX em pixels nativos (x1 e x3) — C carga a/b por estágio · S soltura · V cabeça do projétil · I impacto", fL, ivory, x0, 824);
            for (int k = 0; k < 4; k++)
            {
                g.DrawString(titles[k], fS, ivory, x0 + k * (PW + 16) + 4, 84 + PH - 18);
                g.DrawString(titles[k], fS, ivory, x0 + k * (PW + 16) + 4, 350 + PH - 18);
            }
            for (int i = 0; i < names.Count; i++) g.DrawString(names[i], fS, ivory, stripX + xs[i] * 3, 888 + 31 * 3 + 2);
            g.DrawString("Camadas: piso → VFX de chão (sombra do projétil, anel de impacto) → criaturas por profundidade (carga/soltura logo após o conjurador; impacto logo após o alvo) → projétil e rastro → barras de vida.", fS, ivory, 20, 1030);
            g.DrawString("Aditivo = halo/brilho/rastro quente; normal com alfa binário = núcleo, cabeça, fagulhas; normal semitransparente = fumaça e sombra. Alvo do estudo: Moon Wolf do atlas do protótipo, com o HitFlash procedural de Arena.cs.", fS, ivory, 20, 1048);
            bmp.Save(outPath, ImageFormat.Png);
        }
    }
}
