// Builds a camera-style quadcopter body in SolidWorks, sized around the F450 project's bought parts.
// Usage: BuildCameraDrone.exe <output folder> <item> [<item> ...]
// Items: lower cover deck arm camera motor propccw propcw esc battery esp32 mpu receiver power assembly exploded
// All sizes are in millimetres and are my own design values: the reference was one picture with no dimensions.
// Height is SolidWorks Y (up), the front of the drone is +X, left is plan +y.
using System;
using System.Collections.Generic;
using System.IO;
using SolidWorks.Interop.sldworks;

static class BuildCameraDrone
{
    const double Motor = 160.87;                 // motor centre, forward and sideways: same 455 mm wheelbase as the F450
    const double PivX = 72, PivY = 56;           // centre of the round arm root
    const double Seam = 34, Top = 58, Wall = 2.5, Floor = 3, LugT = 6, DeckUp = 21, DeckT = 3;
    const double ArmH = 18, ArmHalf = 15.5, ArmIn = 12.6, Bolt = 8.1, HeadD = 40, HeadRoof = 5, FootUp = -48;
    const double MotorHoleA = 19, MotorHoleB = 16;       // from an F450-size arm drawing, fits 2212 motors
    // bought parts: sizes from listings, so measure the real ones
    const double MotorDia = 28, MotorLen = 24, PropDia = 254, PropPitch = 114.3, HubH = 7;
    const double BatL = 75, BatW = 34, BatH = 26.5, EscL = 45, EscW = 24, EscH = 11;
    const double EspL = 51.8, EspW = 28.2, MpuL = 21, MpuW = 16, RxL = 47, RxW = 26.2, RxH = 15, PcbT = 1.6, PinH = 8.5;
    static readonly double ArmL = Math.Sqrt((Motor - PivX) * (Motor - PivX) + (Motor - PivY) * (Motor - PivY));
    static readonly double ArmA = Math.Atan2(Motor - PivY, Motor - PivX);

    static ISldWorks sw; static IModelDoc2 doc; static ISketchManager sk;
    static string outDir;
    static readonly string Tpl = @"C:\SheridanTemplates\";
    static double M(double mm) { return mm / 1000.0; }
    static readonly double Q = Math.Sqrt(0.5);
    static readonly int[] pm = { 1, -1 };

    [STAThread]
    static int Main(string[] a)
    {
        outDir = a[0]; Directory.CreateDirectory(outDir);
        string pid = System.Environment.GetEnvironmentVariable("SW_PID"); // optional: use one particular running SolidWorks
        sw = (ISldWorks)(pid == null ? Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application")) : Running("SolidWorks_PID_" + pid));
        if (sw == null || (pid != null && sw.GetProcessID().ToString() != pid)) throw new Exception("SolidWorks not found");
        int bad = 0;
        for (int i = 1; i < a.Length; i++)
        {
            var t = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                switch (a[i])
                {
                    case "lower": Lower(); break;
                    case "cover": Cover(); break;
                    case "deck": Deck(); break;
                    case "arm": Arm(); break;
                    case "camera": Camera(); break;
                    case "motor": Motor_(); break;
                    case "propccw": Prop(+1, "Prop_10x4.5_CCW"); break;
                    case "propcw": Prop(-1, "Prop_10x4.5_CW"); break;
                    case "esc": Esc(); break;
                    case "battery": Battery(); break;
                    case "esp32": Esp32(); break;
                    case "mpu": Mpu(); break;
                    case "receiver": Receiver(); break;
                    case "power": PowerBoard(); break;
                    case "assembly": Assembly(false); break;
                    case "exploded": Assembly(true); break;
                    default: throw new Exception("unknown item");
                }
            }
            catch (Exception e) { bad++; Console.WriteLine("FAILED " + a[i] + ": " + e.Message + "\n" + e.StackTrace); }
            Console.WriteLine("  [" + a[i] + " " + t.Elapsed.TotalSeconds.ToString("0.0") + " s]");
        }
        return bad;
    }

    [System.Runtime.InteropServices.DllImport("ole32.dll")] static extern int GetRunningObjectTable(int r, out System.Runtime.InteropServices.ComTypes.IRunningObjectTable t);
    [System.Runtime.InteropServices.DllImport("ole32.dll")] static extern int CreateBindCtx(int r, out System.Runtime.InteropServices.ComTypes.IBindCtx c);
    static object Running(string want)
    {
        System.Runtime.InteropServices.ComTypes.IRunningObjectTable t; GetRunningObjectTable(0, out t);
        System.Runtime.InteropServices.ComTypes.IEnumMoniker e; t.EnumRunning(out e);
        var m = new System.Runtime.InteropServices.ComTypes.IMoniker[1];
        while (e.Next(1, m, IntPtr.Zero) == 0)
        { System.Runtime.InteropServices.ComTypes.IBindCtx c; CreateBindCtx(0, out c); string n; m[0].GetDisplayName(c, null, out n); if (n == want) { object o; t.GetObject(m[0], out o); return o; } }
        return null;
    }

    // ---------- helpers ----------
    static void NewPart()
    {
        doc = (IModelDoc2)sw.NewDocument(Tpl + "Part-SHERIDAN-mm.prtdot", 0, 0, 0);
        if (doc == null) throw new Exception("could not create part from template");
        sk = doc.SketchManager;
    }
    static IFeature Plane(int index) // 0 front, 1 top, 2 right
    {
        int n = 0;
        for (var f = (IFeature)doc.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature())
            if (f.GetTypeName2() == "RefPlane" && n++ == index) return f;
        throw new Exception("plane not found");
    }
    static void Begin(IFeature plane)
    {
        doc.ClearSelection2(true);
        if (!plane.Select2(false, 0)) throw new Exception("plane select");
        sk.InsertSketch(true); sk.AddToDB = true; sk.DisplayWhenAdded = false;
    }
    static IFeature End(string name)
    {
        sk.AddToDB = false; sk.DisplayWhenAdded = true;
        sk.InsertSketch(true);
        var f = (IFeature)doc.FeatureByPositionReverse(0);
        if (name != null) f.Name = name;
        return f;
    }
    static void Line(double x1, double y1, double x2, double y2)
    { if (sk.CreateLine(M(x1), M(y1), 0, M(x2), M(y2), 0) == null) throw new Exception("line"); }
    static void Arc3(double x1, double y1, double x2, double y2, double xm, double ym)
    { if (sk.Create3PointArc(M(x1), M(y1), 0, M(x2), M(y2), 0, M(xm), M(ym), 0) == null) throw new Exception("arc"); }
    static void Circle(double x, double y, double d)
    { if (sk.CreateCircleByRadius(M(x), M(y), 0, M(d / 2)) == null) throw new Exception("circle"); }
    static void Poly(params double[] p)
    { int n = p.Length; for (int i = 0; i < n; i += 2) Line(p[i], p[i + 1], p[(i + 2) % n], p[(i + 3) % n]); }
    static void Rect(double cx, double cy, double w, double h)
    { Poly(cx - w / 2, cy - h / 2, cx + w / 2, cy - h / 2, cx + w / 2, cy + h / 2, cx - w / 2, cy + h / 2); }
    // rounded rectangle, turned by deg
    static void RRect(double cx, double cy, double w, double h, double r, double deg)
    {
        double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a), W = w / 2, H = h / 2, k = r * (1 - Q);
        r = Math.Min(r, Math.Min(W, H) - 0.01); k = r * (1 - Q);
        double[,] v = { {-W+r,-H},{W-r,-H},{W,-H+r},{W,H-r},{W-r,H},{-W+r,H},{-W,H-r},{-W,-H+r} };
        double[,] m = { {W-k,-H+k},{W-k,H-k},{-W+k,H-k},{-W+k,-H+k} };
        Func<double, double, double> X = (x, y) => cx + x * c - y * s, Y = (x, y) => cy + x * s + y * c;
        for (int i = 0; i < 4; i++)
        {
            int p = 2 * i, q = p + 1, n = (p + 2) % 8;
            Line(X(v[p,0],v[p,1]), Y(v[p,0],v[p,1]), X(v[q,0],v[q,1]), Y(v[q,0],v[q,1]));
            Arc3(X(v[q,0],v[q,1]), Y(v[q,0],v[q,1]), X(v[n,0],v[n,1]), Y(v[n,0],v[n,1]), X(m[i,0],m[i,1]), Y(m[i,0],m[i,1]));
        }
    }
    // Every extrude is mid-plane around the middle of [lo, hi], so its direction can never be wrong.
    static IFeature Boss(IFeature sketch, double lo, double hi, string name)
    {
        doc.ClearSelection2(true); sketch.Select2(false, 0);
        double mid = (lo + hi) / 2; bool off = Math.Abs(mid) > 1e-9;
        var f = (IFeature)doc.FeatureManager.FeatureExtrusion3(true, false, false, 6, 0, M(hi - lo), 0, false, false, false, false,
            0, 0, false, false, false, false, true, true, true, off ? 3 : 0, M(Math.Abs(mid)), mid < 0);
        if (f == null) throw new Exception("extrude failed: " + name);
        f.Name = name; return f;
    }
    static IFeature Cut(IFeature sketch, double lo, double hi, string name)
    {
        doc.ClearSelection2(true); sketch.Select2(false, 0);
        double mid = (lo + hi) / 2; bool off = Math.Abs(mid) > 1e-9;
        var f = (IFeature)doc.FeatureManager.FeatureCut4(true, false, false, 6, 0, M(hi - lo), 0, false, false, false, false,
            0, 0, false, false, false, false, false, true, true, true, true, false, off ? 3 : 0, M(Math.Abs(mid)), mid < 0, false);
        if (f == null) throw new Exception("cut failed: " + name);
        f.Name = name; return f;
    }
    static double[] Colour(int rgb)
    { return new double[] { ((rgb >> 16) & 255) / 255.0, ((rgb >> 8) & 255) / 255.0, (rgb & 255) / 255.0, 0.6, 0.8, 0.3, 0.3, 0, 0 }; }
    static void Paint(IFeature f, int rgb) { f.SetMaterialPropertyValues2(Colour(rgb), 2, null); }

    static void Finish(string name, int rgb)
    {
        doc.MaterialPropertyValues = Colour(rgb);
        doc.ForceRebuild3(false);
        int errs = 0;
        for (var f = (IFeature)doc.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature())
        { bool w; if (f.GetErrorCode2(out w) != 0) { errs++; Console.WriteLine("  feature problem: " + f.Name + (w ? " (warning)" : "")); } }
        var part = (IPartDoc)doc;
        var b = (double[])part.GetPartBox(true);
        var bodies = (object[])part.GetBodies2(0, false);
        var mp = (IMassProperty)doc.Extension.CreateMassProperty();
        doc.ShowNamedView2("*Isometric", 7); doc.ViewZoomtofit2(); doc.ClearSelection2(true);
        Save(name + ".SLDPRT"); Save(name + ".STEP");
        doc.SaveBMP(Path.Combine(outDir, "images", name + ".bmp"), 1200, 900);
        Console.WriteLine(string.Format("{0}: X {1:0.0}..{2:0.0}  up {3:0.0}..{4:0.0}  Z {5:0.0}..{6:0.0}  bodies {7}  volume {8:0} mm3  errors {9}",
            name, b[0] * 1e3, b[3] * 1e3, b[1] * 1e3, b[4] * 1e3, b[2] * 1e3, b[5] * 1e3, bodies.Length, mp.Volume * 1e9, errs));
        sw.CloseDoc(doc.GetTitle());
    }
    static void Save(string file)
    {
        string dir = file.EndsWith(".STEP") ? Path.Combine(outDir, "step") : outDir;
        Directory.CreateDirectory(dir); Directory.CreateDirectory(Path.Combine(outDir, "images"));
        int e = 0, w = 0;
        if (!doc.Extension.SaveAs(Path.Combine(dir, file), 0, 1, null, ref e, ref w)) throw new Exception("save " + file + " error " + e);
    }

    static IFeature Box(double cx, double cy, double w, double h, double lo, double hi, string n) { Begin(Plane(1)); Rect(cx, cy, w, h); return Boss(End("Sk " + n), lo, hi, n); }
    static IFeature Disc(double x, double y, double d, double lo, double hi, string n) { Begin(Plane(1)); Circle(x, y, d); return Boss(End("Sk " + n), lo, hi, n); }

    // body outline, left half from rear to front (x, half width); the right half is its mirror
    static readonly double[] SeamPts = { -100, 22, -88, 38, 90, 38, 94, 43, 106, 43, 112, 36 };
    static readonly double[] TopPts = { -88, 12, -78, 22, 52, 24, 56, 25, 62, 25, 66, 22 };
    static double[] Full(double[] h)
    {
        int n = h.Length / 2; var p = new double[4 * n];
        for (int i = 0; i < n; i++) { p[2*i] = h[2*i]; p[2*i+1] = h[2*i+1]; int j = 2 * n - 1 - i; p[2*j] = h[2*i]; p[2*j+1] = -h[2*i+1]; }
        return p;
    }
    static double[] Inset(double[] p, double d) // moves every side inwards by d (points run clockwise)
    {
        int n = p.Length / 2; var q = new double[2 * n];
        for (int i = 0; i < n; i++)
        {
            int a = (i + n - 1) % n, b = (i + 1) % n;
            double ax = p[2*i] - p[2*a], ay = p[2*i+1] - p[2*a+1], bx = p[2*b] - p[2*i], by = p[2*b+1] - p[2*i+1];
            double la = Math.Sqrt(ax*ax + ay*ay), lb = Math.Sqrt(bx*bx + by*by); ax /= la; ay /= la; bx /= lb; by /= lb;
            double nx = ay + by, ny = -ax - bx, k = d / (1 + ax * bx + ay * by);
            q[2*i] = p[2*i] + nx * k; q[2*i+1] = p[2*i+1] + ny * k;
        }
        return q;
    }
    static void EachCorner(Action<double, double, double> f) // pivot x, pivot y, arm direction
    { foreach (int sx in pm) foreach (int sy in pm) f(sx * PivX, sy * PivY, Math.Atan2(sy * Math.Sin(ArmA), sx * Math.Cos(ArmA))); }

    static void Lower()
    {
        NewPart(); var top = Plane(1); var right = Plane(2);
        Begin(top); Poly(Full(SeamPts)); Boss(End("Sk body"), 0, Seam, "Body");
        Begin(top); Poly(Inset(Full(SeamPts), Wall)); Cut(End("Sk inside"), Floor, Seam + 1, "Inside");
        EachCorner((x, y, a) =>
        {
            string n = (x > 0 ? "front " : "rear ") + (y > 0 ? "left" : "right"); int s = Math.Sign(y);
            Box(x, s * (36.5 + PivY) / 2, 36, PivY - 36.5, 0, LugT, "Arm lug " + n);
            Disc(x, y, 36, 0, LugT, "Arm seat " + n);
        });
        Begin(top);
        EachCorner((x, y, a) => { foreach (int i in pm) foreach (int j in pm)
            Circle(x + i * Bolt * Math.Cos(a) - j * Bolt * Math.Sin(a), y + i * Bolt * Math.Sin(a) + j * Bolt * Math.Cos(a), 3.4); });
        Cut(End("Sk arm bolts"), -1, LugT + 1, "Arm bolt holes M3");
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Rect(56.7 * sx, 37 * sy, 13, 8);
        Cut(End("Sk wire openings"), 8, 18, "ESC wire openings");
        Begin(top); Rect(0, -37, 14, 8); Cut(End("Sk USB"), 10, 19, "ESP32 USB opening");
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Circle(34 * sx, 28 * sy, 7);
        Boss(End("Sk deck posts"), Floor - 1, DeckUp, "Deck posts");
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Circle(58 * sx, 19 * sy, 8);
        Boss(End("Sk cover posts"), Floor - 1, Seam, "Cover posts");
        Begin(top); foreach (int a in pm) foreach (int c in pm) Circle(84 + 15.25 * a, 15.25 * c, 6);
        Boss(End("Sk power posts"), Floor - 1, 8, "Power board posts");
        Begin(top); foreach (int a in pm) foreach (int c in pm) Circle(84 + 15.25 * a, 15.25 * c, 2.5);
        Cut(End("Sk power screws"), Floor, 9, "Power board screw holes");
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Circle(34 * sx, 28 * sy, 2.5);
        Cut(End("Sk deck screws"), DeckUp - 12, DeckUp + 1, "Deck screw holes");
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Circle(58 * sx, 19 * sy, 2.5);
        Cut(End("Sk cover screws"), Seam - 14, Seam + 1, "Cover screw holes");
        Begin(top); foreach (int s in pm) Circle(92, 8 * s, 3.4); Cut(End("Sk camera screws"), -1, Floor + 1, "Camera screw holes");
        // sketches on the Right Plane have x = -Z = plan y reversed in sign, so both sides are drawn as mirrored pairs
        Begin(right); foreach (int s in pm) Circle(9 * s, Floor + 11, 3.5); Cut(End("Sk antennas"), -102, -95, "Antenna holes");
        foreach (int s in pm) { Begin(right); Circle(27 * s, 17, 16); Paint(Boss(End("Sk eye " + s), 110, 115, "Front eye " + (s > 0 ? "A" : "B")), 0x151515); }
        Begin(right); foreach (int s in pm) Circle(27 * s, 17, 9); Cut(End("Sk eye lens"), 113, 116, "Eye lens");
        Finish("Body_Lower", 0x4A4C50);
    }
    static IFeature OffsetPlane(double up)
    {
        doc.ClearSelection2(true); Plane(1).Select2(false, 0);
        var pl = (IFeature)doc.FeatureManager.InsertRefPlane(8, M(up), 0, 0, 0, 0); if (pl == null) throw new Exception("plane");
        pl.Name = "Height " + up; return pl;
    }
    static void Cover()
    {
        // drawn at its place in the drone: underside at the seam
        NewPart(); var top = Plane(1); double[] a = Full(SeamPts), b = Full(TopPts);
        var p1 = OffsetPlane(Seam); Begin(p1); Poly(a); var s1 = End("Sk seam");
        var p2 = OffsetPlane(Top); Begin(p2); Poly(b); var s2 = End("Sk roof");
        doc.ClearSelection2(true);
        if (!doc.Extension.SelectByID2(s1.Name, "SKETCH", M(a[2]), M(Seam), M(-a[3]), false, 1, null, 0)) throw new Exception("section 1");
        if (!doc.Extension.SelectByID2(s2.Name, "SKETCH", M(b[2]), M(Top), M(-b[3]), true, 1, null, 0)) throw new Exception("section 2");
        var f = (IFeature)doc.FeatureManager.InsertProtrusionBlend2(false, true, false, 1, 0, 0, 1, 1, true, true, false, 0, 0, 0, true, true, true, 0);
        if (f == null) throw new Exception("loft failed"); f.Name = "Cover shape";
        doc.ClearSelection2(true);
        IFace2 under = null;
        foreach (IBody2 body in (object[])((IPartDoc)doc).GetBodies2(0, false)) foreach (IFace2 face in (object[])body.GetFaces())
        { var n = (double[])face.Normal; if (n[1] < -0.99) under = face; }
        if (under == null || !((IEntity)under).Select4(false, null)) throw new Exception("underside face");
        doc.InsertFeatureShell(M(Wall), false);
        foreach (var pl in new[] { p1, p2 }) { doc.ClearSelection2(true); pl.Select2(false, 0); doc.BlankRefGeom(); }
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Circle(58 * sx, 19 * sy, 8);
        Boss(End("Sk posts"), Seam, Top - 2, "Screw posts");
        Begin(top); foreach (int sx in pm) foreach (int sy in pm) Circle(58 * sx, 19 * sy, 3.4);
        Cut(End("Sk screws"), Seam - 1, Top + 1, "Cover screws M3x35");
        Finish("Body_Cover", 0x5A5C60);
    }
    static void Deck()
    {
        NewPart(); Begin(Plane(1)); RRect(0, 0, 90, 66, 4, 0); Boss(End("Sk deck"), 0, DeckT, "Deck");
        Begin(Plane(1)); foreach (int sx in pm) foreach (int sy in pm) Circle(34 * sx, 28 * sy, 3.4);
        foreach (int s in pm) RRect(0, 21 * s, 24, 4, 1.9, 0);
        Cut(End("Sk holes"), -1, DeckT + 1, "Screw holes and strap slots");
        Finish("Battery_Deck", 0x2B2D31);
    }
    static void Arm()
    {
        // X runs from the arm root to the motor, height 0 is the underside of the arm
        NewPart(); var top = Plane(1); var front = Plane(0); double L = ArmL, x1 = L - 26;
        Disc(0, 0, 34, 0, ArmH, "Root");
        Box((8 + L) / 2, 0, L - 8, 2 * ArmHalf, 0, ArmH, "Beam");
        Disc(L, 0, HeadD, 0, ArmH, "Motor head");
        Begin(top); Rect((24 + x1) / 2, 0, x1 - 24, 2 * ArmIn); Cut(End("Sk ESC bay"), -1, ArmH - 4, "ESC bay");
        Begin(top); Rect(3, 0, 44, 9); Cut(End("Sk root wires"), -1, ArmH - 4, "Wire channel to body");
        Begin(top); Circle(L, 0, HeadD - 6); Cut(End("Sk head inside"), -1, ArmH - HeadRoof, "Motor screw access");
        Begin(top); Rect(L - 20, 0, 16, 12); Cut(End("Sk motor wires"), -1, ArmH - HeadRoof, "Wire channel to motor");
        Begin(front); Poly(L + 11, 15, L + 19.5, 15, L + 27, FootUp, L + 20, FootUp); Boss(End("Sk leg"), -6, 6, "Landing leg");
        Begin(top); Circle(L, 0, 8);
        foreach (int s in pm) { Circle(L + s * MotorHoleA / 2 * Q, s * MotorHoleA / 2 * Q, 3.5); Circle(L + s * MotorHoleB / 2 * Q, -s * MotorHoleB / 2 * Q, 3.5); }
        Cut(End("Sk motor holes"), ArmH - HeadRoof - 0.5, ArmH + 1, "Motor mount 16 x 19");
        Begin(top); Rect(L - 15, 0, 6, 12); Cut(End("Sk wire exit"), ArmH - HeadRoof - 0.5, ArmH + 1, "Motor wire exit");
        Begin(top); foreach (int i in pm) foreach (int j in pm) Circle(i * Bolt, j * Bolt, 3.4); Cut(End("Sk bolts"), -1, ArmH + 1, "Root bolt holes M3");
        Begin(top); foreach (int s in pm) foreach (double x in new[] { 54.0, 82.0 }) Rect(x, 14 * s, 5, 4);
        Cut(End("Sk ties"), -1, 2.5, "Cable tie notches");
        Finish("Camera_Drone_Arm", 0x3A3C40);
    }
    static void Camera()
    {
        // look-alike housing for the front camera; height 0 is the underside of the body
        NewPart(); var right = Plane(2);
        Box(98, 0, 26, 32, -5, 0, "Mount"); 
        foreach (int s in pm) Box(98, 14.5 * s, 16, 3, -24, -4, "Side " + (s > 0 ? "A" : "B"));
        Box(99, 0, 24, 27, -30, -9, "Camera body");
        Begin(right); Circle(0, -19.5, 15); Paint(Boss(End("Sk lens"), 110, 114, "Lens ring"), 0x101010);
        Begin(right); Circle(0, -19.5, 10); Cut(End("Sk glass"), 112.5, 115, "Lens glass");
        Begin(Plane(1)); foreach (int s in pm) Circle(92, 8 * s, 2.5); Cut(End("Sk screws"), -8, 1, "Screw holes");
        Finish("Camera_Dummy", 0x222326);
    }

    // ---------- bought parts (simple shapes, correct outside size) ----------
    static IFeature Round(double d, double lo, double hi, string n) { return Disc(0, 0, d, lo, hi, n); }
    static void Motor_()
    {
        NewPart(); var top = Plane(1);
        Paint(Round(MotorDia, 0, 4, "Mounting base"), 0x2A2A2A);
        Paint(Round(22, 4, 7, "Stator"), 0xB87333);
        Round(MotorDia, 7, 22, "Rotor bell"); Round(18, 22, MotorLen, "Bell top");
        Paint(Round(6, MotorLen, MotorLen + 14, "Prop shaft"), 0xC8C8C8);
        Paint(Round(11, MotorLen + HubH, MotorLen + HubH + 5, "Prop nut"), 0x202020);
        Begin(top);
        foreach (int s in new[] { 1, -1 }) { Circle(s * MotorHoleA / 2 * Q, s * MotorHoleA / 2 * Q, 2.5); Circle(s * MotorHoleB / 2 * Q, -s * MotorHoleB / 2 * Q, 2.5); }
        Cut(End("Sk mount holes"), -1, 3.5, "M3 mount holes 16 x 19");
        Begin(top); for (int k = 0; k < 6; k++) Circle(11 * Math.Cos(k * Math.PI / 3), 11 * Math.Sin(k * Math.PI / 3), 3.4);
        Cut(End("Sk vents"), 19, 23, "Cooling openings");
        Finish("Motor_2212_920KV", 0x9A9DA3);
    }
    static void Prop(int hand, string name)
    {
        // hand +1 = turns counter-clockwise seen from above. Blade shape is assumed, diameter and pitch are real.
        NewPart(); var right = Plane(2);
        Round(13, 0, HubH, "Hub");
        double[] r = { 5, 30, 62, 98, PropDia / 2 }, chord = { 9, 21, 25, 19, 8 }, thick = { 4, 2.8, 2.2, 1.6, 1.0 };
        foreach (int side in new[] { 1, -1 })
        {
            var sks = new List<IFeature>(); var pts = new List<double[]>();
            for (int i = 0; i < r.Length; i++)
            {
                doc.ClearSelection2(true); right.Select2(false, 0);
                var pl = (IFeature)doc.FeatureManager.InsertRefPlane(side > 0 ? 8 : 8 + 256, M(r[i]), 0, 0, 0, 0);
                if (pl == null) throw new Exception("plane");
                pl.Name = "Station " + (side * r[i]);
                double th = Math.Min(Math.Atan(PropPitch / (2 * Math.PI * r[i])), 35 * Math.PI / 180);
                double u = side * hand * Math.Cos(th) * chord[i] / 2, v = Math.Sin(th) * chord[i] / 2, y0 = HubH / 2;
                double tu = -Math.Sin(th) * side * hand * thick[i] / 2, tv = Math.Cos(th) * thick[i] / 2;
                Begin(pl);
                if (sk.CreateEllipse(0, M(y0), 0, M(u), M(y0 + v), 0, M(tu), M(y0 + tv), 0) == null) throw new Exception("ellipse");
                sks.Add(End("Sk blade " + (side * r[i])));
                pts.Add(new[] { side * r[i], y0 + v, -u });
                pl.Select2(false, 0); doc.BlankRefGeom();
            }
            doc.ClearSelection2(true);
            for (int i = 0; i < sks.Count; i++)
                if (!doc.Extension.SelectByID2(sks[i].Name, "SKETCH", M(pts[i][0]), M(pts[i][1]), M(pts[i][2]), i > 0, 1, null, 0)) throw new Exception("select section");
            var f = (IFeature)doc.FeatureManager.InsertProtrusionBlend2(false, true, false, 1, 0, 0, 1, 1, true, true, false, 0, 0, 0, true, true, true, 0);
            if (f == null) throw new Exception("loft failed");
            f.Name = side > 0 ? "Blade A" : "Blade B";
        }
        Begin(Plane(1)); Circle(0, 0, 6.2); Cut(End("Sk bore"), -1, HubH + 1, "Bore");
        Finish(name, hand > 0 ? 0xF08A1E : 0x3A3A3A);
    }
    static void WireStubs(double x0, double x1, double h, double d, params double[] ys)
    {
        Begin(Plane(2)); foreach (double y in ys) Circle(y, h, d);
        Boss(End("Sk wires " + x0), Math.Min(x0, x1), Math.Max(x0, x1), "Wires " + x0);
    }
    static void Esc()
    {
        NewPart(); Begin(Plane(1)); RRect(0, 0, EscL, EscW, 3, 0); Boss(End("Sk body"), 0, EscH, "Body");
        WireStubs(EscL / 2 - 0.5, EscL / 2 + 6, EscH / 2, 3, -7, 0, 7); WireStubs(-EscL / 2 - 6, -EscL / 2 + 0.5, EscH / 2, 3, -5, 5);
        Finish("ESC_30A", 0xD8B020);
    }
    static void Battery()
    {
        NewPart(); Begin(Plane(1)); RRect(0, 0, BatL, BatW, 3, 0); Boss(End("Sk pack"), 0, BatH, "Pack");
        WireStubs(BatL / 2 - 0.5, BatL / 2 + 8, 19, 4, -6, 6);
        Finish("Battery_3S_2200mAh", 0x1F5FA8);
    }
    static void Esp32()
    {
        NewPart(); double b = PinH, t = PinH + PcbT;
        Begin(Plane(1)); RRect(0, 0, EspL, EspW, 1.5, 0); Boss(End("Sk board"), b, t, "Board");
        foreach (int s in new[] { 1, -1 }) Paint(Box(0, 12.7 * s, 38.1, 2.5, 0, b, "Header " + (s > 0 ? "A" : "B")), 0x303030);
        Paint(Box(EspL / 2 - 12.75, 0, 25.5, 18, t, t + 3.1, "WROOM module"), 0xC0C4C8);
        Paint(Box(-EspL / 2 + 2.5, 0, 6, 7.5, t, t + 2.6, "Micro USB"), 0xB0B4B8);
        Begin(Plane(1)); foreach (int s in new[] { 1, -1 }) foreach (int q in new[] { 1, -1 }) Circle(23.3 * s, 11.6 * q, 2.8);
        Cut(End("Sk holes"), b - 0.0, t + 0.5, "Mounting holes");
        Finish("ESP32_DevKit", 0x1B1D22);
    }
    static void Mpu()
    {
        NewPart(); double b = 2.5, t = b + PcbT;
        Box(0, 0, MpuL, MpuW, b, t, "Board");
        Paint(Box(0, -6.5, 20.3, 2.5, 0, b, "Header"), 0x303030);
        Paint(Box(0, 0, 4, 4, t, t + 0.9, "MPU6050 chip"), 0x101010);
        Begin(Plane(1)); foreach (int s in new[] { 1, -1 }) Circle(7.6 * s, 5.4, 3); Cut(End("Sk holes"), b - 1, t + 1, "Mounting holes");
        Finish("MPU6050_GY521", 0x2456B8);
    }
    static void Receiver()
    {
        NewPart(); Begin(Plane(1)); RRect(0, 0, RxL, RxW, 2, 0); Boss(End("Sk case"), 0, RxH, "Case");
        Begin(Plane(1)); Rect(-RxL / 2 + 5, 0, 8, 18); Cut(End("Sk pins"), RxH - 6, RxH + 1, "Pin opening");
        WireStubs(RxL / 2 - 0.5, RxL / 2 + 25, 11, 1.5, -9, 9);
        Finish("Receiver_FS-iA6B", 0x2B2B2E);
    }

    static void PowerBoard()
    {
        // 36 x 50 x 4 mm board with 30.5 mm hole spacing, as on the common PDB-XT60 boards
        NewPart(); Box(0, 0, 36, 50, 0, PcbT, "Board"); Paint(Box(0, 0, 14, 14, PcbT, 4, "Regulators"), 0x202020);
        Begin(Plane(1)); foreach (int a in pm) foreach (int c in pm) Circle(15.25 * a, 15.25 * c, 3); Cut(End("Sk holes"), -1, 3, "Mounting holes");
        Finish("Power_Board", 0x1E1F24);
    }
    // ---------- assembly ----------
    static IAssemblyDoc asm; static IMathUtility mu;
    static IComponent2 Place(string part, double x, double y, double up, double deg, string label)
    {
        string p = Path.Combine(outDir, part + ".SLDPRT");
        var c = (IComponent2)asm.AddComponent5(p, 0, "", false, "", 0, 0, 0);
        if (c == null) throw new Exception("could not add " + part);
        c.Select4(false, null, false); asm.UnfixComponent();
        double a = deg * Math.PI / 180, k = Math.Cos(a), s = Math.Sin(a);
        var want = new double[] { k, 0, -s, 0, 1, 0, s, 0, k, M(x), M(up), M(-y), 1, 0, 0, 0 };
        c.Transform2 = (MathTransform)mu.CreateTransform(want);
        var got = (double[])((IMathTransform)c.Transform2).ArrayData;
        for (int i = 0; i < 12; i++) if (Math.Abs(got[i] - want[i]) > 1e-6) throw new Exception(part + " was not placed correctly");
        c.Select4(false, null, false); asm.FixComponent();
        return c;
    }
    static void Assembly(bool exploded) // exploded = same parts, lid, battery and deck lifted and ESCs lowered to show the inside
    {
        mu = (IMathUtility)sw.GetMathUtility(); var open = new List<string>();
        foreach (var f in Directory.GetFiles(outDir, "*.SLDPRT"))
        {
            if (Path.GetFileName(f).StartsWith("~")) continue;
            int e = 0, w = 0; var d = (IModelDoc2)sw.OpenDoc6(f, 1, 1, "", ref e, ref w);
            if (d == null) throw new Exception("open " + f + " error " + e); open.Add(d.GetTitle());
        }
        doc = (IModelDoc2)sw.NewDocument(Tpl + "Assembly-SHERIDAN-mm.asmdot", 0, 0, 0); asm = (IAssemblyDoc)doc;
        string name = exploded ? "Camera_Drone_Exploded" : "Camera_Drone_Assembly";
        Place("Body_Lower", 0, 0, 0, 0, ""); Place("Body_Cover", 0, 0, exploded ? 125 : 0, 0, ""); Place("Camera_Dummy", 0, 0, 0, 0, "");
        Place("Battery_Deck", 0, 0, DeckUp + (exploded ? 65 : 0), 0, ""); Place("Power_Board", 84, 0, 8, 0, "");
        EachCorner((x, y, a) =>
        {
            double d = a * 180 / Math.PI, mx = Math.Sign(x) * Motor, my = Math.Sign(y) * Motor, up = LugT;
            Place("Camera_Drone_Arm", x, y, up, d, ""); Place("Motor_2212_920KV", mx, my, up + ArmH, d, "");
            // same directions as the firmware: front left and rear right turn clockwise
            var pr = Place(x * y > 0 ? "Prop_10x4.5_CW" : "Prop_10x4.5_CCW", mx, my, up + ArmH + MotorLen, d + (x > 0 ? 75 : 105), "");
            pr.SetMaterialPropertyValues2(Colour(0x26282B), 1, null);
            Place("ESC_30A", x + 68 * Math.Cos(a), y + 68 * Math.Sin(a), up + ArmH - 4 - EscH - (exploded ? 45 : 0), d, "");
        });
        Place("Battery_3S_2200mAh", 0, 0, DeckUp + DeckT + (exploded ? 80 : 0), 0, "");
        Place("ESP32_DevKit", 0, -9, Floor, 90, ""); Place("MPU6050_GY521", 26, 0, Floor, 0, ""); Place("Receiver_FS-iA6B", -62, 0, Floor, 180, "");
        doc.ForceRebuild3(false);
        var im = asm.InterferenceDetectionManager; im.TreatCoincidenceAsInterference = false; im.IncludeMultibodyPartInterferences = false;
        var hits = im.GetInterferences() as object[]; Console.WriteLine("interferences: " + (hits == null ? 0 : hits.Length));
        if (hits != null) foreach (IInterference h in hits)
        { string s = "  " + (h.Volume * 1e9).ToString("0.000") + " mm3:"; foreach (IComponent2 c in (object[])h.Components) s += " " + c.Name2; Console.WriteLine(s); }
        im.Done(); Console.WriteLine("components: " + asm.GetComponentCount(true));
        var b = (double[])asm.GetBox(0);
        Console.WriteLine(string.Format("size: {0:0.0} x {1:0.0} x {2:0.0} mm", (b[3] - b[0]) * 1e3, (b[4] - b[1]) * 1e3, (b[5] - b[2]) * 1e3));
        doc.ClearSelection2(true); Save(name + ".SLDASM");
        if (exploded)
        {
            doc.ShowNamedView2("*Isometric", -1); doc.ViewZoomtofit2(); doc.SaveBMP(Path.Combine(outDir, "images", "Exploded.bmp"), 1600, 1200); Save(name + ".SLDASM");
            sw.CloseDoc(doc.GetTitle()); foreach (var t in open) sw.CloseDoc(t); return;
        }
        Save(name + ".STEP");
        foreach (var v in new[] { "*Isometric", "*Top", "*Right", "*Bottom" })
        { doc.ShowNamedView2(v, -1); doc.ViewZoomtofit2(); doc.SaveBMP(Path.Combine(outDir, "images", "Assembly_" + v.Substring(1) + ".bmp"), 1600, 1200); }
        // same angle as the reference picture: from the front, looking down
        doc.ShowNamedView2("*Right", -1); ((IModelView)doc.ActiveView).RotateAboutCenter(0.75, 0); doc.ViewZoomtofit2();
        doc.SaveBMP(Path.Combine(outDir, "images", "Assembly_Picture_view.bmp"), 1600, 1200);
        doc.ShowNamedView2("*Isometric", -1); doc.ViewZoomtofit2(); Save(name + ".SLDASM");
        sw.CloseDoc(doc.GetTitle()); foreach (var t in open) sw.CloseDoc(t);
    }
}