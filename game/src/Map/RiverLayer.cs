using Godot;
using Sim.Map;

namespace Game;

/// <summary>
/// Rivers from map/geography.json, drawn over the map in every map mode as one triangle-strip mesh (built once per
/// data load). The vertex shader widens each strip with the zoom: rivers keep a width in map pixels when close and a
/// minimum width on screen when far; minor rivers fade out at low zoom. One draw call, so it costs nothing per frame
/// beyond a uniform.
/// </summary>
public partial class RiverLayer : MeshInstance2D
{
    ShaderMaterial mat = null!;

    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rivers.gdshader") };
        Material = mat;
    }

    public void Build(GeographyData? geo)
    {
        Mesh = null;
        foreach (var copy in copies) copy.QueueFree();
        copies.Clear();
        Visible = geo != null && geo.Rivers.Count > 0;
        if (!Visible) return;
        var verts = new List<Vector2>();
        var colors = new List<Color>();
        var uvs = new List<Vector2>();
        var idx = new List<int>();
        foreach (var r in geo!.Rivers)
        {
            int n = r.Points.Length / 2;
            if (n < 2) continue;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++) pts[i] = new Vector2((float)r.Points[2 * i], (float)r.Points[2 * i + 1]);
            // Arc length, to grow the width from the upstream to the downstream flow.
            var along = new float[n];
            for (int i = 1; i < n; i++) along[i] = along[i - 1] + pts[i].DistanceTo(pts[i - 1]);
            float total = Math.Max(1e-3f, along[n - 1]);
            int start = verts.Count;
            for (int i = 0; i < n; i++)
            {
                var segIn = i > 0 ? (pts[i] - pts[i - 1]).Normalized() : (pts[1] - pts[0]).Normalized();
                var segOut = i < n - 1 ? (pts[i + 1] - pts[i]).Normalized() : segIn;
                var n1 = new Vector2(-segIn.Y, segIn.X);
                var n2 = new Vector2(-segOut.Y, segOut.X);
                var m = n1 + n2;
                m = m.LengthSquared() < 1e-6f ? n1 : m.Normalized();
                float miter = 1f / Math.Max(0.5f, m.Dot(n1));
                var mn = m * miter;                              // |mn| <= 2
                double flow = r.Flow + (r.FlowEnd - r.Flow) * (along[i] / total);
                float width = (float)Math.Clamp(0.8 + 1.1 * Math.Log10(Math.Max(1, flow) / 20.0), 0.6, 4.5); // map pixels
                var col = new Color(mn.X * 0.25f + 0.5f, mn.Y * 0.25f + 0.5f, width / 8f, 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    verts.Add(pts[i]);
                    colors.Add(col);
                    uvs.Add(new Vector2(side, r.Class));
                }
                if (i > 0)
                {
                    int a = start + (i - 1) * 2, b = start + i * 2;
                    idx.Add(a); idx.Add(a + 1); idx.Add(b);
                    idx.Add(a + 1); idx.Add(b + 1); idx.Add(b);
                }
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        Mesh = mesh;
        // A map that wraps: the same mesh again one map width either side (MapWrap).
        if (MapWrap.On)
            foreach (float dx in new[] { -MapWrap.Width, MapWrap.Width })
            {
                var copy = new MeshInstance2D { Mesh = mesh, Material = mat, Position = new Vector2(dx, 0) };
                AddChild(copy);
                copies.Add(copy);
            }
    }

    readonly List<MeshInstance2D> copies = new();

    public void SetZoom(float zoom) => mat.SetShaderParameter("zoom", zoom);
}
