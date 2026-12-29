// Builds the F450 drone parts and assembly in SolidWorks through its API.
// Usage: BuildDrone.exe <output folder> <item> [<item> ...]
// Items: bottom top arm motor propccw propcw esc battery esp32 mpu receiver assembly
//
// All sizes are in millimetres. Height is SolidWorks Y (up). Plan views are drawn on the Top Plane.
// [S] = from a published drawing or listing, [A] = assumed, so measure the real part.
using System;
using System.Collections.Generic;
using System.IO;
using SolidWorks.Interop.sldworks;

static class BuildDrone
{
    // ---------------- DIMENSIONS ----------------
    const double Wheelbase = 455;      // [S] HJ450 drawing, motor to diagonal motor
    const double StackHeight = 40;     // [S] HJ450 drawing, outside of plates
    const double LegHeight = 53;       // [S] HJ450 drawing, motor face to foot
    const double PlateT = 1.8;         // [S] replacement plate listing
    const double HeadDia = 41;         // [S] HJ450 drawing
    const double HeadBore = 10;        // [S] HJ450 drawing
    const double MotorHoleA = 19, MotorHoleB = 16, MotorHoleDia = 3.5; // [S] HJ450 drawing
    const double ShoulderR = 61.2;     // [S] F450 outline, where the arm meets the plate
    const double ArmRootHalf = 15.5, ArmWaistHalf = 12, ArmHeadHalf = 16.5; // [S] scaled from drawings
    const double BeamDepth = 11, SkinT = 3, RailT = 2.5; // [A]
    const double HeadT = 4, LegT = 5, TabT = 4;          // [A]
    const double MotorDia = 28, MotorLen = 24;           // [S] 2212 920KV listing
    const double PropDia = 254, PropPitch = 114.3;       // [S] 10 x 4.5 inch
    const double HubH = 7;                               // [A]
    const double BatL = 75, BatW = 34, BatH = 26.5;      // [S] Zeee "shorty" listing
    const double EscL = 45, EscW = 24, EscH = 11;        // [S] 30A SimonK listing
    const double EspL = 51.8, EspW = 28.2;               // [S] one user's measurement
    const double MpuL = 21, MpuW = 16;                   // [S] GY-521 listings
    const double RxL = 47, RxW = 26.2, RxH = 15;         // [S] FS-iA6B listings
    const double PcbT = 1.6, PinH = 8.5;                 // [A]
    // --------------------------------------------

    static ISldWorks sw; static IModelDoc2 doc; static ISketchManager sk;
    static string outDir;
    // Folder holding the part and assembly templates (set SW_TEMPLATES before running)
    static readonly string Tpl = (System.Environment.GetEnvironmentVariable("SW_TEMPLATES") ?? @"C:\SolidWorksTemplates").TrimEnd('\\') + "\\";
    static double M(double mm) { return mm / 1000.0; }
    static readonly double Q = Math.Sqrt(0.5);

    [STAThread]
    static int Main(string[] a)
    {
        outDir = a[0]; Directory.CreateDirectory(outDir);
        sw = (ISldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
        int bad = 0;
        for (int i = 1; i < a.Length; i++)
        {
            var t = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                switch (a[i])
                {
                    case "bottom": BottomPlate(); break;
                    case "top": TopPlate(); break;
                    case "arm": Arm(); break;
                    case "motor": Motor(); break;
                    case "propccw": Prop(+1, "Prop_10x4.5_CCW"); break;
                    case "propcw": Prop(-1, "Prop_10x4.5_CW"); break;
                    case "esc": Esc(); break;
                    case "battery": Battery(); break;
                    case "esp32": Esp32(); break;
                    case "mpu": Mpu(); break;
                    case "receiver": Receiver(); break;
                    case "assembly": Assembly(); break;
                    default: throw new Exception("unknown item");
                }
            }
            catch (Exception e) { bad++; Console.WriteLine("FAILED " + a[i] + ": " + e.Message + "\n" + e.StackTrace); }
            Console.WriteLine("  [" + a[i] + " " + t.Elapsed.TotalSeconds.ToString("0.0") + " s]");
        }
        return bad;
    }

    // ---------- helpers ----------
    static void NewPart()
    {
        doc = (IModelDoc2)sw.NewDocument(Tpl + "part-mm.prtdot", 0, 0, 0);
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

    // ---------- frame ----------
    static void BottomPlate()
    {
        NewPart(); var top = Plane(1);
        Begin(top);
        // outline: one quarter, mirrored into the four corners
        foreach (int sx in new[] { 1, -1 }) foreach (int sy in new[] { 1, -1 })
        {
            Line(27.3 * sx, 56.8 * sy, 32.2 * sx, 54.4 * sy);
            Line(32.2 * sx, 54.4 * sy, 54.2 * sx, 32.5 * sy);
            Arc3(54.2 * sx, 32.5 * sy, 62.2 * sx, 28.2 * sy, 57.8 * sx, 29.4 * sy);
            Line(62.2 * sx, 28.2 * sy, 85 * sx, 28.2 * sy);
            Line(85 * sx, 28.2 * sy, 90 * sx, 23.2 * sy);
        }
        Line(-27.3, 56.8, 27.3, 56.8); Line(-27.3, -56.8, 27.3, -56.8);
        Line(90, -23.2, 90, 23.2); Line(-90, -23.2, -90, 23.2);
        Boss(End("Sk outline"), 0, PlateT, "Plate");

        Begin(top);
        foreach (int s in new[] { 1, -1 })
        {
            RRect(0, 37.7 * s, 31.1, 11.9, 2, 0); RRect(45.5 * s, 0, 11.9, 31.1, 2, 0);
            RRect(0, 8.6 * s, 27.7, 2.9, 1.45, 0);
            foreach (int t in new[] { 1, -1 }) { RRect(70.2 * s, 16.6 * t, 31.5, 4.5, 2.25, 0); RRect(34.6 * s, 34.6 * t, 14, 10, 2, 45 * s * t); }
        }
        RRect(0, 0, 37.6, 2.9, 1.45, 0);
        Cut(End("Sk slots"), -1, PlateT + 1, "Slots and strap openings");
        Begin(top);
        foreach (var p in ArmHoles(54.2, 10.5)) Circle(p[0], p[1], 3.2);
        Cut(End("Sk arm screws"), -1, PlateT + 1, "Arm screw holes");
        Finish("Bottom_Plate", 0x23262B);
    }
    static List<double[]> ArmHoles(double r, double half)
    {
        var l = new List<double[]>();
        for (int k = 0; k < 4; k++) foreach (int s in new[] { 1, -1 })
        { double a = Math.PI / 4 + k * Math.PI / 2; l.Add(new[] { r * Math.Cos(a) - s * half * Math.Sin(a), r * Math.Sin(a) + s * half * Math.Cos(a) }); }
        return l;
    }
    static void TopPlate()
    {
        NewPart(); var top = Plane(1);
        double h = 107.5 / 2, d = (ShoulderR - 0.4) / Q - h; // [S] 107.5 square, small gap to the arm
        Begin(top);
        Poly(h, -d, h, d, d, h, -d, h, -h, d, -h, -d, -d, -h, d, -h);
        Boss(End("Sk outline"), 0, PlateT, "Plate");
        Begin(top);
        foreach (int s in new[] { 1, -1 })
        {
            RRect(0, 38.5 * s, 32, 9, 4.5, 0); RRect(0, 22.5 * s, 32, 10, 5, 0);
            RRect(38.5 * s, 0, 9, 32, 4.5, 0); RRect(22.5 * s, 0, 10, 32, 5, 0);
        }
        Cut(End("Sk slots"), -1, PlateT + 1, "Slots");
        Begin(top);
        foreach (var p in ArmHoles(ShoulderR - 6, 11.5)) Circle(p[0], p[1], 2.8);
        foreach (var p in ArmHoles(ShoulderR - 25.5, 8.25)) Circle(p[0], p[1], 2.8);
        Cut(End("Sk arm screws"), -1, PlateT + 1, "Arm screw holes");
        Finish("Top_Plate", 0x23262B);
    }

    // Arm edge: an arc through root, waist and head.
    static double armR0 = ShoulderR, armR1 = Wheelbase / 2 - 11.5, eCx, eCy, eR;
    static void EdgeSetup()
    {
        double x1 = armR0, y1 = ArmRootHalf, x2 = (armR0 + armR1) / 2, y2 = ArmWaistHalf, x3 = armR1, y3 = ArmHeadHalf;
        double D = 2 * (x1 * (y2 - y3) + x2 * (y3 - y1) + x3 * (y1 - y2));
        double s1 = x1 * x1 + y1 * y1, s2 = x2 * x2 + y2 * y2, s3 = x3 * x3 + y3 * y3;
        eCx = (s1 * (y2 - y3) + s2 * (y3 - y1) + s3 * (y1 - y2)) / D;
        eCy = (s1 * (x3 - x2) + s2 * (x1 - x3) + s3 * (x2 - x1)) / D;
        eR = Math.Sqrt((x1 - eCx) * (x1 - eCx) + (y1 - eCy) * (y1 - eCy));
    }
    static double Edge(double r) { return eCy - Math.Sqrt(eR * eR - (r - eCx) * (r - eCx)); }

    static void Triangle(double[] p, double inset) // draws the triangle shrunk by inset on every side
    {
        double cx = (p[0] + p[2] + p[4]) / 3, cy = (p[1] + p[3] + p[5]) / 3;
        var n = new double[3, 3];
        for (int i = 0; i < 3; i++)
        {
            int j = (i + 1) % 3; double nx = -(p[2*j+1] - p[2*i+1]), ny = p[2*j] - p[2*i], L = Math.Sqrt(nx * nx + ny * ny); nx /= L; ny /= L;
            double c = nx * p[2*i] + ny * p[2*i+1]; if (nx * cx + ny * cy < c) { nx = -nx; ny = -ny; c = -c; }
            n[i, 0] = nx; n[i, 1] = ny; n[i, 2] = c + inset;
        }
        var q = new double[6];
        for (int i = 0; i < 3; i++)
        {
            int j = (i + 2) % 3; double det = n[i,0] * n[j,1] - n[j,0] * n[i,1];
            q[2*i] = (n[i,2] * n[j,1] - n[j,2] * n[i,1]) / det; q[2*i+1] = (n[i,0] * n[j,2] - n[j,0] * n[i,2]) / det;
        }
        Poly(q);
    }

    static void Arm()
    {
        // X = distance from the drone centre, up = height above the underside of the bottom plate
        NewPart(); EdgeSetup(); var front = Plane(0); var top = Plane(1);
        double T = StackHeight, tabTop = T - PlateT, hr = Wheelbase / 2, r0 = armR0, r1 = armR1, rm = (r0 + r1) / 2;
        int[] pm = { 1, -1 };

        Begin(top);
        foreach (int s in pm) Arc3(r0, s * Edge(r0), r1, s * Edge(r1), rm, s * Edge(rm));
        Line(r0, -Edge(r0), r0, Edge(r0)); Line(r1, -Edge(r1), r1, Edge(r1));
        Boss(End("Sk top skin"), T - SkinT, T, "Top skin");

        Begin(top);
        foreach (int s in pm)
        {
            Arc3(r0, s * Edge(r0), r1, s * Edge(r1), rm, s * Edge(rm));
            Arc3(r0, s * (Edge(r0) - RailT), r1, s * (Edge(r1) - RailT), rm, s * (Edge(rm) - RailT));
            Line(r0, s * Edge(r0), r0, s * (Edge(r0) - RailT)); Line(r1, s * Edge(r1), r1, s * (Edge(r1) - RailT));
        }
        Boss(End("Sk rails"), T - BeamDepth, T - 1, "Side rails");

        Begin(top); Circle(hr, 0, HeadDia);
        Boss(End("Sk head"), T - HeadT, T, "Motor head");

        Begin(top);
        Poly(30.4, -12.5, 50.2, -12.5, 50.2, -15.5, r0 + 1, -15.5, r0 + 1, 15.5, 50.2, 15.5, 50.2, 12.5, 30.4, 12.5);
        Boss(End("Sk tab"), tabTop - TabT, tabTop, "Tab under top plate");

        Begin(top); foreach (int s in pm) Rect((50.2 + r0) / 2, 10.5 * s, r0 - 50.2, 10);
        Boss(End("Sk posts"), PlateT, tabTop, "Posts to bottom plate");

        // sloping gussets that carry the load from the posts into the rails
        foreach (int s in pm)
        {
            Begin(front); Poly(55, PlateT, 63, PlateT, 92, T - BeamDepth + 1, 92, T - 2, 62, T - 2, 62, tabTop - 1, 55, tabTop - 1);
            Boss(End("Sk gusset " + (s > 0 ? "A" : "B")), s > 0 ? 10.2 : -13, s > 0 ? 13 : -10.2, "Gusset " + (s > 0 ? "A" : "B"));
        }

        Begin(front);
        double foot = T - LegHeight;
        Poly(209, T - 3, 247.5, T - 3, 246, foot, 232, foot);
        Boss(End("Sk leg"), -LegT / 2, LegT / 2, "Landing leg");
        Begin(front);
        Poly(216.8, 31, 243.3, 31, 242.8, 13, 225, 13); Poly(226.9, 9, 242.7, 9, 242.1, -8, 234.7, -8);
        Cut(End("Sk leg windows"), -LegT, LegT, "Leg windows");

        // truss pattern in the top skin
        Begin(top);
        double a0 = 66, a1 = 205; int bays = 8;
        for (int i = 0; i < bays; i++) foreach (int s in pm)
        {
            double xa = a0 + (a1 - a0) * i / bays, xb = a0 + (a1 - a0) * (i + 1) / bays;
            double ya = s * (Edge(xa) - RailT + 1.0), yb = s * (Edge(xb) - RailT + 1.0);
            if (i % 2 == 0) { Triangle(new[] { xa, 0, xb, 0, xa, ya }, 1.0); Triangle(new[] { xb, 0, xb, yb, xa, ya }, 1.0); }
            else { Triangle(new[] { xa, 0, xb, 0, xb, yb }, 1.0); Triangle(new[] { xa, 0, xb, yb, xa, ya }, 1.0); }
        }
        Cut(End("Sk truss"), T - SkinT - 0.5, T + 1, "Truss openings");

        Begin(top); RRect(49, 0, 21, 9.6, 2, 0);
        Cut(End("Sk tab window"), tabTop - TabT - 1, tabTop + 1, "Tab window");

        // motor mount
        Begin(top); Circle(hr, 0, HeadBore);
        foreach (int s in pm) { Circle(hr + s * MotorHoleA / 2 * Q, s * MotorHoleA / 2 * Q, MotorHoleDia); Circle(hr + s * MotorHoleB / 2 * Q, -s * MotorHoleB / 2 * Q, MotorHoleDia); }
        Cut(End("Sk motor holes"), T - HeadT, T + 1, "Motor mount 16 x 19");
        Begin(top);
        for (int k = 0; k < 4; k++)
        {
            double c = k * Math.PI / 2, w = 22 * Math.PI / 180, ri = 9, ro = 17;
            Func<double, double, double> X = (r, t) => hr + r * Math.Cos(t), Y = (r, t) => r * Math.Sin(t);
            Arc3(X(ri, c - w), Y(ri, c - w), X(ri, c + w), Y(ri, c + w), X(ri, c), Y(ri, c));
            Arc3(X(ro, c - w), Y(ro, c - w), X(ro, c + w), Y(ro, c + w), X(ro, c), Y(ro, c));
            Line(X(ri, c - w), Y(ri, c - w), X(ro, c - w), Y(ro, c - w)); Line(X(ri, c + w), Y(ri, c + w), X(ro, c + w), Y(ro, c + w));
        }
        Cut(End("Sk head openings"), T - HeadT, T + 1, "Head openings");

        // screw pilot holes
        Begin(top); foreach (int s in pm) { Circle(r0 - 6, 11.5 * s, 2.1); Circle(r0 - 25.5, 8.25 * s, 2.1); }
        Cut(End("Sk top screws"), tabTop - 8, tabTop + 1, "Top plate screw holes");
        Begin(top); foreach (int s in pm) Circle(54.2, 10.5 * s, 2.5);
        Cut(End("Sk bottom screws"), PlateT - 1, PlateT + 8, "Bottom plate screw holes");
        Finish("Arm", 0xC8201E);
    }

    // ---------- bought parts (simple shapes, correct outside size) ----------
    static IFeature Disc(double d, double lo, double hi, string n) { Begin(Plane(1)); Circle(0, 0, d); return Boss(End("Sk " + n), lo, hi, n); }
    static IFeature Box(double cx, double cy, double w, double h, double lo, double hi, string n) { Begin(Plane(1)); Rect(cx, cy, w, h); return Boss(End("Sk " + n), lo, hi, n); }

    static void Motor()
    {
        NewPart(); var top = Plane(1);
        Paint(Disc(MotorDia, 0, 4, "Mounting base"), 0x2A2A2A);
        Paint(Disc(22, 4, 7, "Stator"), 0xB87333);
        Disc(MotorDia, 7, 22, "Rotor bell"); Disc(18, 22, MotorLen, "Bell top");
        Paint(Disc(6, MotorLen, MotorLen + 14, "Prop shaft"), 0xC8C8C8);
        Paint(Disc(11, MotorLen + HubH, MotorLen + HubH + 5, "Prop nut"), 0x202020);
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
        Disc(13, 0, HubH, "Hub");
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
    static void Assembly()
    {
        mu = (IMathUtility)sw.GetMathUtility();
        var open = new List<string>();
        foreach (var f in Directory.GetFiles(outDir, "*.SLDPRT"))
        {
            if (Path.GetFileName(f).StartsWith("~")) continue;
            int e = 0, w = 0; var d = (IModelDoc2)sw.OpenDoc6(f, 1, 1, "", ref e, ref w);
            if (d == null) throw new Exception("open " + f + " error " + e); open.Add(d.GetTitle());
        }
        doc = (IModelDoc2)sw.NewDocument(Tpl + "assembly-mm.asmdot", 0, 0, 0); asm = (IAssemblyDoc)doc;
        double T = StackHeight, r = Wheelbase / 2, tp = T;
        Place("Bottom_Plate", 0, 0, 0, 0, ""); Place("Top_Plate", 0, 0, T - PlateT, 0, "");
        // The front of the drone is +X. 45 = front left, 135 = rear left, 225 = rear right, 315 = front right.
        for (int k = 0; k < 4; k++)
        {
            double d = 45 + 90 * k, a = d * Math.PI / 180, x = r * Math.Cos(a), y = r * Math.Sin(a); bool frontArm = k == 0 || k == 3;
            var arm = Place("Arm", 0, 0, 0, d, "");
            if (!frontArm) arm.SetMaterialPropertyValues2(Colour(0xE8E8E8), 1, null);
            Place("Motor_2212_920KV", x, y, T, d, "");
            Place(k % 2 == 0 ? "Prop_10x4.5_CW" : "Prop_10x4.5_CCW", x, y, T + MotorLen, d + 90, "");
            Place("ESC_30A", 122 * Math.Cos(a), 122 * Math.Sin(a), T - BeamDepth - EscH, d, "");
        }
        Place("Battery_3S_2200mAh", 0, 0, PlateT, 0, "");
        Place("MPU6050_GY521", 0, 0, tp, 0, ""); Place("ESP32_DevKit", 0, -25, tp, 0, ""); Place("Receiver_FS-iA6B", 0, 24, tp, 0, "");
        doc.ForceRebuild3(false);

        var im = asm.InterferenceDetectionManager; im.TreatCoincidenceAsInterference = false; im.IncludeMultibodyPartInterferences = false;
        var hits = im.GetInterferences() as object[]; int n = hits == null ? 0 : hits.Length;
        Console.WriteLine("interferences: " + n);
        if (hits != null) foreach (IInterference h in hits)
        { string s = "  " + (h.Volume * 1e9).ToString("0.000") + " mm3:"; foreach (IComponent2 c in (object[])h.Components) s += " " + c.Name2; Console.WriteLine(s); }
        im.Done();
        Console.WriteLine("components: " + asm.GetComponentCount(true));
        var b = (double[])asm.GetBox(0);
        Console.WriteLine(string.Format("size: {0:0.0} x {1:0.0} x {2:0.0} mm", (b[3] - b[0]) * 1e3, (b[4] - b[1]) * 1e3, (b[5] - b[2]) * 1e3));
        doc.ClearSelection2(true);
        Save("F450_Drone_Assembly.SLDASM"); Save("F450_Drone_Assembly.STEP");
        foreach (var v in new[] { "*Isometric", "*Top", "*Front" })
        { doc.ShowNamedView2(v, -1); doc.ViewZoomtofit2(); doc.SaveBMP(Path.Combine(outDir, "images", "Assembly_" + v.Substring(1) + ".bmp"), 1600, 1200); }
        doc.ShowNamedView2("*Isometric", -1); doc.ViewZoomtofit2();
        Save("F450_Drone_Assembly.SLDASM");
        sw.CloseDoc(doc.GetTitle()); foreach (var t in open) sw.CloseDoc(t);
    }
}
