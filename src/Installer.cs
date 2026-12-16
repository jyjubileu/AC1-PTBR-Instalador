// Instalador da tradução PT-BR do Assassin's Creed (PC). C# 5 / .NET Framework 4 (csc do Windows). Gerado por tools/build_installer.py.
// Porte do tools/repack.py: aplica build/ptbr.patch (recurso embutido) nas entradas dos forges. Cada entrada é conferida por
// SHA-1 (original e resultado descomprimido esperado) e a compressão é conferida descomprimindo de volta.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Lzo
{
    // LZO1X: mesmo formato do lzo1x_decompress (o jogo descomprime com ele).
    public static byte[] Decompress(byte[] s, int ip, int outLen)
    {
        byte[] o = new byte[outLen]; int op = 0, t, st;
        if (s[ip] > 17) { t = s[ip++] - 17; Array.Copy(s, ip, o, op, t); ip += t; op += t; st = t < 4 ? t : 4; }
        else st = 0;
        while (true)
        {
            t = s[ip++]; int dist, len;
            if (t < 16)
            {
                if (st == 0)
                {
                    if (t == 0) { while (s[ip] == 0) { t += 255; ip++; } t += 15 + s[ip++]; }
                    t += 3; Array.Copy(s, ip, o, op, t); ip += t; op += t; st = 4; continue;
                }
                if (st == 4) { dist = 1 + 0x800 + (t >> 2) + (s[ip++] << 2); len = 3; }
                else { dist = 1 + (t >> 2) + (s[ip++] << 2); len = 2; }
            }
            else if (t >= 64) { dist = 1 + ((t >> 2) & 7) + (s[ip++] << 3); len = (t >> 5) + 1; }
            else if (t >= 32)
            {
                len = t & 31; if (len == 0) { while (s[ip] == 0) { len += 255; ip++; } len += 31 + s[ip++]; }
                dist = 1 + ((s[ip] | s[ip + 1] << 8) >> 2); ip += 2; len += 2;
            }
            else
            {
                int hi = (t & 8) << 11; len = t & 7; if (len == 0) { while (s[ip] == 0) { len += 255; ip++; } len += 7 + s[ip++]; }
                int d = hi + ((s[ip] | s[ip + 1] << 8) >> 2); ip += 2;
                if (d == 0) break; // fim do stream
                dist = d + 0x4000; len += 2;
            }
            if (dist > op) throw new InvalidDataException("LZO: distância inválida");
            for (int i = 0; i < len; i++, op++) o[op] = o[op - dist];
            st = s[ip - 2] & 3;
            if (st != 0) { Array.Copy(s, ip, o, op, st); ip += st; op += st; }
        }
        if (op != outLen) throw new InvalidDataException("LZO: tamanho descomprimido errado");
        return o;
    }

    // Compressor LZO1X guloso (hash de 4 bytes). Não reproduz o lzo1x_999 byte a byte, mas gera stream LZO1X válido;
    // Block() confere cada chunk descomprimindo de volta.
    public static byte[] Compress(byte[] d, int off, int len)
    {
        var o = new MemoryStream(len + len / 16 + 64); int statePos = -1;
        int[] head = new int[1 << 14], prev = new int[len]; for (int i = 0; i < head.Length; i++) head[i] = -1;
        int ip = 0, lit = 0;
        Action<int> insert = p => { int hh = (int)((BitConverter.ToUInt32(d, off + p) * 0x9E3779B1u) >> 18); prev[p] = head[hh]; head[hh] = p; };
        Action<int> emitLit = n =>
        {
            if (n == 0) return;
            if (o.Length == 0 && n <= 238) o.WriteByte((byte)(17 + n));
            else if (n <= 3) { var b = o.GetBuffer(); b[statePos] |= (byte)n; }
            else if (n <= 18) o.WriteByte((byte)(n - 3));
            else { o.WriteByte(0); int tt = n - 18; while (tt > 255) { o.WriteByte(0); tt -= 255; } o.WriteByte((byte)tt); }
            o.Write(d, off + ip - n, n);
        };
        while (ip + 4 <= len)
        {
            int ml = 0, dist = 0, depth = 64; // cadeia de hash: maior match entre os 64 candidatos mais recentes
            insert(ip);
            for (int c = prev[ip]; c >= 0 && depth-- > 0; c = prev[c])
            {
                int l = 0; while (ip + l < len && d[off + c + l] == d[off + ip + l]) l++;
                if (l > ml) { ml = l; dist = ip - c; if (ip + l == len) break; }
            }
            if (ml >= 4 || (ml == 3 && dist <= 0x800)) // M2 aceita tamanho 3
            {
                emitLit(ip - lit);
                if (ml <= 8 && dist <= 0x800)
                {
                    statePos = (int)o.Length; o.WriteByte((byte)(((ml - 1) << 5) | (((dist - 1) & 7) << 2))); o.WriteByte((byte)((dist - 1) >> 3));
                }
                else
                {
                    int u, lim, code;
                    if (dist <= 0x4000) { code = 32; lim = 31; u = (dist - 1) << 2; }
                    else { int dd = dist - 0x4000; code = 16 | ((dd >> 11) & 8); lim = 7; u = (dd & 0x3fff) << 2; }
                    if (ml - 2 <= lim) o.WriteByte((byte)(code | (ml - 2)));
                    else { o.WriteByte((byte)code); int r = ml - 2 - lim; while (r > 255) { o.WriteByte(0); r -= 255; } o.WriteByte((byte)r); }
                    statePos = (int)o.Length; o.WriteByte((byte)u); o.WriteByte((byte)(u >> 8));
                }
                for (int j = ip + 1; j < ip + ml && j + 4 <= len; j++) insert(j);
                ip += ml; lit = ip;
            }
            else ip++;
        }
        ip = len; emitLit(len - lit);
        o.WriteByte(17); o.WriteByte(0); o.WriteByte(0);
        return o.ToArray();
    }
}

static class Forge
{
    const int HDR = 0x1b8, HDR_SIZE = 0x18b, NAME_STRIDE = 0xbc, CHUNK = 0x8000;
    static readonly byte[] MAGIC = { 0x33, 0xaa, 0xfb, 0x57, 0x99, 0xfa, 0x04, 0x10 };
    public static Action<string> Log = Console.WriteLine;

    static byte[] ReadAt(FileStream f, long p, int n)
    {
        var b = new byte[n]; f.Position = p; int r = 0;
        while (r < n) { int k = f.Read(b, r, n - r); if (k <= 0) throw new EndOfStreamException(); r += k; }
        return b;
    }
    static uint U32(FileStream f, long p) { return BitConverter.ToUInt32(ReadAt(f, p, 4), 0); }
    static long U64(FileStream f, long p) { return BitConverter.ToInt64(ReadAt(f, p, 8), 0); }
    static void W32(FileStream f, long p, uint v) { f.Position = p; f.Write(BitConverter.GetBytes(v), 0, 4); }
    static void W64(FileStream f, long p, long v) { f.Position = p; f.Write(BitConverter.GetBytes(v), 0, 8); }
    static void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }

    // (tabela, n, índice, nomes) — igual ao repack.table
    static long[] Table(FileStream f)
    {
        long fat = U64(f, 0xd); Check(U32(f, fat + 4) == 1, "forge com mais de uma tabela de índice");
        long t = U64(f, fat + 0x20); return new long[] { t, U32(f, t), U64(f, t + 8), U64(f, t + 0x20) };
    }
    static long TailEnd(FileStream f)
    {
        var tb = Table(f); long n = tb[1], idx = tb[2];
        return n > 1 ? U64(f, idx + 16 * (n - 2)) + HDR + U32(f, idx + 16 * (n - 2) + 12) : U64(f, tb[0] + 0x10);
    }

    public static byte[] Block(byte[] data)
    {
        var sizes = new MemoryStream(); var body = new MemoryStream(); int n = 0;
        for (int i = 0; i < data.Length; i += CHUNK, n++)
        {
            int dl = Math.Min(CHUNK, data.Length - i); byte[] c = Lzo.Compress(data, i, dl);
            if (c.Length * 10 > dl * 9) { c = new byte[dl]; Array.Copy(data, i, c, 0, dl); } // regra do encoder original
            else
            {
                byte[] back = Lzo.Decompress(c, 0, dl);
                for (int j = 0; j < dl; j++) if (back[j] != data[i + j]) throw new Exception("auto-teste do compressor falhou");
            }
            sizes.Write(BitConverter.GetBytes((ushort)dl), 0, 2); sizes.Write(BitConverter.GetBytes((ushort)c.Length), 0, 2);
            body.Write(BitConverter.GetBytes(Adler(c)), 0, 4); body.Write(c, 0, c.Length);
        }
        var o = new MemoryStream(); o.Write(MAGIC, 0, 8);
        var w = new BinaryWriter(o); w.Write((ushort)1); w.Write((byte)1); w.Write((ushort)CHUNK); w.Write((ushort)CHUNK); w.Write((ushort)n);
        sizes.WriteTo(o); body.WriteTo(o); return o.ToArray();
    }
    static uint Adler(byte[] c) // zlib.adler32(c, 0): começa em 0, não em 1
    {
        uint a = 0, b = 0; foreach (byte x in c) { a = (a + x) % 65521; b = (b + a) % 65521; } return (b << 16) | a;
    }
    static byte[] ReadBlock(byte[] s, ref int p)
    {
        for (int i = 0; i < 8; i++) Check(s[p + i] == MAGIC[i], "bloco Scimitar esperado");
        int n = BitConverter.ToUInt16(s, p + 15), q = p + 17 + 4 * n; var o = new MemoryStream();
        for (int i = 0; i < n; i++)
        {
            int us = BitConverter.ToUInt16(s, p + 17 + 4 * i), cs = BitConverter.ToUInt16(s, p + 19 + 4 * i); q += 4;
            if (us == cs) o.Write(s, q, cs);
            else { var tmp = new byte[cs]; Array.Copy(s, q, tmp, 0, cs); o.Write(Lzo.Decompress(tmp, 0, us), 0, us); }
            q += cs;
        }
        p = q; return o.ToArray();
    }

    static void Shift(string path, long at, long grow)
    {
        using (var f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite))
        {
            long p = f.Length; f.SetLength(p + grow); var buf = new byte[64 << 20];
            while (p > at)
            {
                long q = Math.Max(at, p - buf.Length); int n = (int)(p - q);
                f.Position = q; int r = 0; while (r < n) r += f.Read(buf, r, n - r);
                f.Position = q + grow; f.Write(buf, 0, n); p = q;
            }
            f.Position = at; f.Write(new byte[grow], 0, (int)grow);
        }
    }

    static byte[] Sha1(byte[] b) { using (var s = SHA1.Create()) return s.ComputeHash(b); }

    public class StrEdit { public int Pos; public byte[] Pt; }
    public class ObjEdit { public int K, EnSz; public List<StrEdit> Strs = new List<StrEdit>(); }
    public class Entry { public string Name; public byte[] OrigSha, NewSha; public int OrigSize; public List<ObjEdit> Objs = new List<ObjEdit>(); }

    public static void RepackEntry(string path, Entry e)
    {
        long i = -1, room; int size; byte[] orig;
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read))
        {
            var tb = Table(f); Check(U64(f, tb[0] + 0x10) == TailEnd(f), "table+0x10 não é o fim da entrada n-2");
            byte[] want = Encoding.ASCII.GetBytes("FILEDATA" + e.Name + "\0"); long n = tb[1], idx = tb[2];
            var offs = new long[n]; for (long k = 0; k < n; k++) offs[k] = U64(f, idx + 16 * k);
            for (long k = 0; k < n && i < 0; k++)
                if (offs[k] + want.Length <= f.Length && ReadAt(f, offs[k], want.Length).SequenceEqual(want)) i = offs[k];
            Check(i >= 0, "entrada não encontrada: " + e.Name);
            int kk = Array.IndexOf(offs, i); size = (int)U32(f, idx + 16 * kk + 12);
            Check(U32(f, tb[3] + NAME_STRIDE * kk) == size && U32(f, i + HDR_SIZE) == size, "campos de tamanho divergem");
            long end = offs.Where(x => x > i).DefaultIfEmpty(f.Length).Min(); room = end - i - HDR;
            orig = ReadAt(f, i + HDR, size);
        }
        Check(size == e.OrigSize && Sha1(orig).SequenceEqual(e.OrigSha), "versão do jogo diferente (" + Path.GetFileName(path) + ": " + e.Name + ")");
        int p = 0; byte[] t = ReadBlock(orig, ref p), d = ReadBlock(orig, ref p); Check(p == size, "entrada com blocos inesperados");
        int nObj = BitConverter.ToUInt16(t, 0); var objs = new List<byte[]>(); int q = 0;
        for (int k = 0; k < nObj; k++) { int sz = (int)BitConverter.ToUInt32(t, 2 + 8 * k + 4); var o = new byte[sz]; Array.Copy(d, q, o, 0, sz); objs.Add(o); q += sz; }
        Check(q == d.Length, "tabela de objetos inconsistente");
        foreach (var oe in e.Objs)
        {
            var o = new List<byte>(objs[oe.K]); int delta = 0;
            foreach (var s in oe.Strs) // já vêm em ordem decrescente de posição
            {
                int old = 4 + 2 * (int)BitConverter.ToUInt32(o.ToArray(), s.Pos);
                o.RemoveRange(s.Pos, old); var nb = new List<byte>(BitConverter.GetBytes((uint)(s.Pt.Length / 2))); nb.AddRange(s.Pt);
                o.InsertRange(s.Pos, nb); delta += nb.Count - old;
            }
            var ob = o.ToArray();
            Array.Copy(BitConverter.GetBytes((uint)(BitConverter.ToUInt32(ob, 4) + delta)), 0, ob, 4, 4);
            Array.Copy(BitConverter.GetBytes((uint)(BitConverter.ToUInt32(ob, oe.EnSz) + delta)), 0, ob, oe.EnSz, 4);
            objs[oe.K] = ob; Array.Copy(BitConverter.GetBytes((uint)ob.Length), 0, t, 2 + 8 * oe.K + 4, 4);
        }
        var nd = objs.SelectMany(x => x).ToArray();
        Check(Sha1(t.Concat(nd).ToArray()).SequenceEqual(e.NewSha), "resultado diferente do esperado (" + e.Name + ")");
        byte[] nw = Block(t).Concat(Block(nd)).ToArray(); long grow = 0;
        if (nw.Length > room) { grow = (nw.Length - room + 0x7fff) / 0x8000 * 0x8000; Shift(path, i + HDR + room, grow); }
        using (var f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite))
        {
            var tb = Table(f); long n = tb[1], idx = tb[2]; int kk = -1;
            for (long k = 0; k < n; k++) { long o = U64(f, idx + 16 * k); if (o == i) kk = (int)k; else if (grow > 0 && o > i) W64(f, idx + 16 * k, o + grow); }
            f.Position = i + HDR; f.Write(nw, 0, nw.Length);
            if (nw.Length < size) f.Write(new byte[size - nw.Length], 0, size - nw.Length);
            W32(f, idx + 16 * kk + 12, (uint)nw.Length); W32(f, tb[3] + NAME_STRIDE * kk, (uint)nw.Length); W32(f, i + HDR_SIZE, (uint)nw.Length);
            W64(f, tb[0] + 0x10, TailEnd(f));
        }
        Log(Path.GetFileName(path) + ": " + e.Name + ": " + size + " -> " + nw.Length + " bytes" + (grow > 0 ? " (+" + grow + " deslocados)" : ""));
    }

    // ptbr.patch -> forge -> entradas
    public static SortedDictionary<string, List<Entry>> LoadPatch()
    {
        var res = new SortedDictionary<string, List<Entry>>();
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ptbr.patch"))
        using (var r = new BinaryReader(s))
        {
            Check(Encoding.ASCII.GetString(r.ReadBytes(8)) == "AC1PTBR\x01", "patch inválido");
            Func<string> str = () => Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
            uint nf = r.ReadUInt32();
            for (uint a = 0; a < nf; a++)
            {
                var list = new List<Entry>(); res[str()] = list; uint ne = r.ReadUInt32();
                for (uint b = 0; b < ne; b++)
                {
                    var e = new Entry { Name = str(), OrigSha = r.ReadBytes(20), OrigSize = r.ReadInt32(), NewSha = r.ReadBytes(20) };
                    uint no = r.ReadUInt32();
                    for (uint c = 0; c < no; c++)
                    {
                        var oe = new ObjEdit { K = r.ReadInt32(), EnSz = r.ReadInt32() }; uint ns = r.ReadUInt32();
                        for (uint x = 0; x < ns; x++) { int pos = r.ReadInt32(); oe.Strs.Add(new StrEdit { Pos = pos, Pt = r.ReadBytes(r.ReadInt32()) }); }
                        e.Objs.Add(oe);
                    }
                    list.Add(e);
                }
            }
        }
        return res;
    }

    public static void Install(string game)
    {
        var patch = LoadPatch(); var paths = patch.Keys.Select(k => Path.Combine(game, k + ".forge")).ToList();
        var missing = paths.Where(x => !File.Exists(x)).ToList();
        Check(missing.Count == 0, "Arquivos não encontrados: " + string.Join(", ", missing.Select(Path.GetFileName)));
        long need = paths.Where(x => !File.Exists(x + ".bak")).Sum(x => new FileInfo(x).Length) + (256L << 20);
        long free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(game))).AvailableFreeSpace;
        Check(free >= need, "Espaço insuficiente: precisa de " + (need >> 20) + " MB livres para os backups.");
        try
        {
            foreach (var kv in patch)
            {
                string path = Path.Combine(game, kv.Key + ".forge");
                if (!File.Exists(path + ".bak")) { Log("Backup: " + kv.Key + ".forge.bak"); File.Copy(path, path + ".bak"); }
                File.Copy(path + ".bak", path, true);
                foreach (var e in kv.Value) RepackEntry(path, e);
            }
        }
        catch (Exception ex)
        {
            Log("\nERRO: " + ex.Message + "\nDesfazendo...");
            foreach (var x in paths) if (File.Exists(x + ".bak")) File.Copy(x + ".bak", x, true);
            throw new Exception("Tradução NÃO instalada; arquivos voltaram ao original do jogo.\nMotivo: " + ex.Message +
                "\n(Testado só na versão Steam. O jogo estava aberto?)");
        }
        Log("\nTradução instalada. Os originais ficam em *.forge.bak (necessários para desinstalar).");
    }

    public static void Uninstall(string game)
    {
        int n = 0;
        foreach (var k in LoadPatch().Keys)
        {
            string p = Path.Combine(game, k + ".forge");
            if (File.Exists(p + ".bak")) { File.Delete(p); File.Move(p + ".bak", p); n++; }
        }
        Log(n > 0 ? n + " arquivos restaurados ao original." : "Nenhum backup encontrado: nada a desinstalar.");
    }

    public static string FindGame()
    {
        var dirs = new List<string> { AppDomain.CurrentDomain.BaseDirectory, Environment.CurrentDirectory };
        string steam = null;
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) if (k != null) steam = k.GetValue("SteamPath") as string; } catch { }
        if (steam == null) steam = @"C:\Program Files (x86)\Steam";
        var libs = new List<string> { steam };
        try
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(steam, @"steamapps\libraryfolders.vdf")), "\"path\"\\s+\"(.+?)\""))
                libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        }
        catch { }
        dirs.AddRange(libs.Select(l => Path.Combine(l, @"steamapps\common\Assassins Creed")));
        foreach (var d in dirs) if (File.Exists(Path.Combine(d, "DataPC.forge"))) return Path.GetFullPath(d).TrimEnd('\\');
        return "";
    }
}

class MainForm : Form
{
    TextBox path = new TextBox { Width = 470 }, log = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 560, Height = 220 };
    ProgressBar prog = new ProgressBar { Width = 560, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 0 };
    Button inst = new Button { Text = "Instalar / atualizar", AutoSize = true }, uninst = new Button { Text = "Desinstalar (restaurar originais)", AutoSize = true };

    public MainForm()
    {
        Text = "Assassin's Creed - Tradução PT-BR"; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Font = SystemFonts.MessageBoxFont;
        var pnl = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Padding = new Padding(12), WrapContents = false };
        var browse = new Button { Text = "Procurar...", AutoSize = true };
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) }; row.Controls.AddRange(new Control[] { path, browse });
        var btns = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 0) }; btns.Controls.AddRange(new Control[] { inst, uninst });
        pnl.Controls.AddRange(new Control[] {
            new Label { Text = "Pasta do Assassin's Creed (onde está DataPC.forge):", AutoSize = true }, row,
            new Label { Text = "Feche o jogo antes de instalar. Os originais ficam em *.forge.bak (~6 GB livres).", AutoSize = true, Margin = new Padding(0, 8, 0, 0) },
            btns, log, prog });
        Controls.Add(pnl);
        path.Text = Forge.FindGame();
        browse.Click += (s, a) =>
        {
            using (var dlg = new FolderBrowserDialog { Description = "Escolha a pasta do Assassin's Creed (onde está DataPC.forge)", SelectedPath = path.Text })
                if (dlg.ShowDialog(this) == DialogResult.OK) path.Text = dlg.SelectedPath;
        };
        inst.Click += (s, a) => Run(Forge.Install, "Instalar");
        uninst.Click += (s, a) => Run(Forge.Uninstall, "Desinstalar");
        Forge.Log = m => BeginInvoke((Action)(() => log.AppendText(m.Replace("\n", "\r\n") + "\r\n")));
    }

    void Run(Action<string> fn, string name)
    {
        string game = path.Text.Trim().Trim('"');
        if (!File.Exists(Path.Combine(game, "DataPC.forge")))
        { MessageBox.Show(this, "DataPC.forge não está nessa pasta. Escolha a pasta do jogo.", "Pasta inválida", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
        if (MessageBox.Show(this, name + " em:\n" + game + "?", name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        inst.Enabled = uninst.Enabled = false; prog.MarqueeAnimationSpeed = 30;
        new Thread(() =>
        {
            string err = null;
            try { fn(game); } catch (Exception ex) { err = ex.Message; Forge.Log("\n" + err); }
            BeginInvoke((Action)(() =>
            {
                prog.MarqueeAnimationSpeed = 0; inst.Enabled = uninst.Enabled = true;
                if (err == null) MessageBox.Show(this, "Concluído.", name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                else MessageBox.Show(this, err, name + " - falhou", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }));
        }) { IsBackground = true }.Start();
    }
}

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2) // modo console para testes: --install|--uninstall "<pasta>"
        {
            try { if (args[0] == "--install") Forge.Install(args[1]); else if (args[0] == "--uninstall") Forge.Uninstall(args[1]); else return 2; return 0; }
            catch (Exception ex) { Console.WriteLine(ex.Message); return 1; }
        }
        Application.EnableVisualStyles(); Application.Run(new MainForm()); return 0;
    }
}
