using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed class TrainingGround
    {
        public static readonly Vector3 Centre = new Vector3(500, 0, 0);
        public static readonly Vector3 Grid = Centre + new Vector3(-44, .67f, -110);
        readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        readonly Transform land;
        readonly Material baseMaterial;
        const string Blue = "30DDEC", Red = "FF477A", Chalk = "ADBBCD";

        public TrainingGround(Material original, bool includeLab = true)
        {
            baseMaterial = original;
            if (!includeLab) return;
            land = new GameObject("Harbour proving ground").transform;
            land.position = Centre;
            Part(land, "Apron", new Vector3(25,-.22f,0), new Vector3(334,.4f,470), "12182A", true);
            Part(land, "Asphalt", new Vector3(0,-.1f,0), new Vector3(110,.2f,350), "252D40", true);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float r = 44 + edge * 7;
                    string color = edge == 1 ? Blue : Red;
                    // A gap leading to the auxiliary tests on the east apron.
                    if (side == 1 && edge == 1)
                    {
                        Stripe(r, -73, 94, 0, color);
                        Stripe(r, 73, 94, 0, color);
                    }
                    else Stripe(side * r, 0, 240, 0, color);
                    for (int k = 0; k < 48; k++)
                    {
                        float a = (k + .5f) * Mathf.PI / 48f;
                        Stripe(-r * Mathf.Cos(a), side * (120 + r * Mathf.Sin(a)),
                            2 * r * Mathf.Tan(Mathf.PI / 96f) + .04f,
                            side * a * Mathf.Rad2Deg, color);
                    }
                }
                for (int z = -110; z <= 110; z += 10)
                    Stripe(44 * side, z, 3, 0, "596680", .11f);
            }
            for (int z = 0; z <= 100; z += 10)
                Stripe(-49f, z, z % 50 == 0 ? 4 : 2, 90, z == 0 ? Red : Chalk, .35f);

            // Tower markers separate the tunnel mouth from the skidpad entrance.
            for (int s = -1; s <= 1; s += 2)
            {
                Part(land, "Tunnel wall", new Vector3(44 + 7.8f*s,3,72), new Vector3(.6f,6,56), "29324A", true);
                for (int z = 46; z <= 98; z += 4)
                    Part(land, "Tunnel strip", new Vector3(44+7.42f*s,3,z), new Vector3(.1f,4.5f,.18f), s < 0 ? Red : Blue);
            }
            Part(land, "Roof", new Vector3(44,6,72), new Vector3(16,.5f,56), "101628", true);
            for (int i = 0; i < 64; i++)
            {
                float t = i * Mathf.PI / 32;
                Stripe(125 + 33 * Mathf.Cos(t), 33 * Mathf.Sin(t), 3.3f, -t * Mathf.Rad2Deg, Blue);
            }
            for (int i = 0; i < 9; i++)
                Part(land, "Slalom marker", new Vector3(78,.55f,-15-i*15), new Vector3(.55f,1.1f,.55f), i%2 == 0 ? Blue : Red);
            Part(land, "Kerb", new Vector3(106,.03f,92), new Vector3(.6f,.1f,30), Red, true);
            for (int s = -1; s <= 1; s += 2)
            {
                var ramp = Part(land, "Slope", new Vector3(80,.86f,90+10*s), new Vector3(11,.2f,20.1f), "4A576B", true);
                ramp.localRotation = Quaternion.Euler(5.71f*s, 0, 0);
            }
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI / 18;
                float h = 9 + 3 * (i * 13 % 17);
                var tower = Part(land, "Skyline", new Vector3(256*Mathf.Cos(a),h/2,275*Mathf.Sin(a)),
                    new Vector3(24,h,21), i%2 == 0 ? "18243B" : "22314C");
                Part(tower, "Crown", new Vector3(0,.49f,0), new Vector3(1.01f,.012f,1.01f), i%3 == 0 ? Red : Blue);
            }
        }

        void Stripe(float x, float z, float length, float yaw, string color, float width = .19f)
        {
            var obj = Part(land, "Paint", new Vector3(x,.012f,z), new Vector3(width,.012f,length), color);
            obj.localRotation = Quaternion.Euler(0,yaw,0);
        }

        public Transform Part(Transform parent, string name, Vector3 local, Vector3 size, string hex,
                              bool solid = false, PrimitiveType shape = PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = local;
            obj.transform.localScale = size;
            if (!solid)
            {
                var collider = obj.GetComponent<Collider>();
                if (collider) { collider.enabled = false; Object.Destroy(collider); }
            }
            obj.GetComponent<MeshRenderer>().sharedMaterial = Tint(hex);
            return obj.transform;
        }

        internal Material Tint(string hex,int kind=0)
        {
            string key = kind==0 ? hex : hex+"-"+kind;
            if (!palette.TryGetValue(key, out var mat))
            {
                ColorUtility.TryParseHtmlString("#" + hex, out var color);
                // The plain test material cannot show finishes, so cars in the lab borrow the city's.
                var source = baseMaterial;
                if (kind!=0 && !source.HasProperty("_Kind")) source = Resources.Load<Material>("HarbourNight");
                mat = new Material(source) { enableInstancing = true };
                mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Kind")) mat.SetFloat("_Kind",kind);
                if (kind==2) mat.EnableKeyword("_CAR_PAINT");
                // Wet roads reflect the finished street, so they draw after it.
                if (kind==5 || kind==20 || kind==21 || kind==29 || kind>=10 && kind<=15) mat.renderQueue=2501;
                // Distant city lights show in front of the finished picture.
                if(kind==26) mat.renderQueue=2502;
                // The sky shell and the distant light sprites have no solid surface.
                if(kind==9 || kind==26) mat.SetShaderPassEnabled("ShadowCaster",false);
                palette.Add(key, mat);
            }
            return mat;
        }

        // Car paint with its finish and a livery cut in a second colour. Plain gloss is the ordinary paint.
        static readonly int SecondColour=Shader.PropertyToID("_Second"),PaintState=Shader.PropertyToID("_State");
        internal Material Coachwork(string hex,int finish,int livery,string second,Chassis car)
        {
            if(finish==0 && livery==0) return Tint(hex,2);
            string key=$"{hex}-2-{finish}-{livery}-{(livery==0?"":second+car.id)}";
            if(palette.TryGetValue(key,out var mat)) return mat;
            mat=new Material(Tint(hex,2));
            if(mat.HasProperty(SecondColour))
            {
                ColorUtility.TryParseHtmlString("#"+second,out var other);
                Vector4 two=other.linear;
                two.w=livery;
                mat.SetVector(SecondColour,two);
                mat.SetVector(PaintState,new Vector4(finish,car.length*.5f,car.height,car.axle*.5f));
            }
            palette.Add(key,mat);
            return mat;
        }

        public void Dispose()
        {
            foreach (var item in palette.Values) Object.Destroy(item);
        }
    }
}
