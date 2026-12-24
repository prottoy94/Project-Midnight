using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Towers behind the street and along the horizon. The shader draws their
        // windows. The outline comes from here: slabs, crosses, steps, pairs and
        // sloping roofs, so no two neighbours share a silhouette.
        const int TowerKind=27;
        static readonly int[] OfficeSkins={0x33475A,0x59646C,0x8A8274,0x40525E,0x978C7C,0x546A70,0x6E7480,0x3C4450};
        static readonly int[] HomeSkins={0xB9AE9C,0xA2ACAC,0xC4B29C,0xAE9A90,0x8C989E,0xC6BFB2,0xA8B29E,0xB6A2A6};

        // The low three bits of each channel tell buildings apart in the shader.
        internal static int Skin(int rgb,int seed)
        {
            var dice=new Dice(seed*7+3);
            return rgb&0xF8F8F8|dice.Pick(8)<<16|dice.Pick(8)<<8|dice.Pick(8);
        }

        readonly struct Plan
        {
            public readonly Vector3 At,Face,Side;
            public readonly float Base;
            public readonly int Skin;
            public readonly bool Office;
            public Plan(Vector3 at,Vector3 face,float low,int skin,bool office)
            {
                At=new Vector3(at.x,0,at.z);Face=face.normalized;Side=Vector3.Cross(Face,Vector3.up);
                Base=low;Skin=skin;Office=office;
            }
            public Vector3 Point(float x,float y,float z)=>At+Side*x+Face*z+Vector3.up*y;
        }

        // One wall. Its roof line may slope from left to right.
        void Wall27(Surface s,Plan t,Vector3 foot,Vector3 n,float width,float low,float left,float right,int id)
        {
            float bay=t.Office?2.3f:2.6f,floor=t.Office?3.8f:2.95f;
            var r=Vector3.Cross(n,Up)*(width*.5f);
            foot.y=0;
            int bays=Mathf.Clamp(Mathf.RoundToInt(width/bay),1,60);
            int floors=Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(left,right)-t.Base)/floor),1,120);
            float V(float y)=>128*floors+1+(y-t.Base)/floor;
            s.Quad(foot-r+Up*low,foot-r+Up*left,foot+r+Up*right,foot+r+Up*low);
            s.Grid(t.Skin,(t.Office?128:0)+id,64*bays+1,65*bays+1,V(low),V(left),V(right));
        }

        // An upright block. Positions are metres from the middle of the plot.
        void Shaft(Plan t,float x,float z,float w,float d,float low,float top,int id=0,float slope=0)
        {
            var s=Paint("FFFFFF",TowerKind);
            Wall27(s,t,t.Point(x,0,z+d*.5f),t.Face,w,low,top-slope,top+slope,id);
            Wall27(s,t,t.Point(x,0,z-d*.5f),-t.Face,w,low,top+slope,top-slope,id+2);
            // Right is the side the first wall ends on.
            Wall27(s,t,t.Point(x+w*.5f,0,z),t.Side,d,low,top+slope,top+slope,id+1);
            Wall27(s,t,t.Point(x-w*.5f,0,z),-t.Side,d,low,top-slope,top-slope,id+3);
            Vector3 a=t.Point(x-w*.5f,top-slope,z-d*.5f),b=t.Point(x-w*.5f,top-slope,z+d*.5f);
            Vector3 c=t.Point(x+w*.5f,top+slope,z+d*.5f),e=t.Point(x+w*.5f,top+slope,z-d*.5f);
            if(Vector3.Cross(b-a,c-a).y>0) s.Quad(a,b,c,e); else s.Quad(a,e,c,b);
            s.Grid(t.Skin,t.Office?128:0,65,66,129,130,130);
        }

        // Ground is the middle of the plot at street level, where the first floor
        // stands. A blank foundation goes deeper, so no gap shows on a slope.
        void Tower(Vector3 ground,Vector3 face,float w,float h,float d,float deep,bool office,int seed)
        {
            var dice=new Dice(seed*13+5);
            var skins=office?OfficeSkins:HomeSkins;
            var t=new Plan(ground,face,ground.y,Skin(skins[dice.Pick(skins.Length)],seed),office);
            var foot0=Paint("FFFFFF",TowerKind);
            foot0.Box(ground-Up*(deep*.5f-.02f),t.Face,new Vector3(w-.1f,deep,d-.1f));
            foot0.Coat(0x5A5E62,64);
            float low=ground.y,top=ground.y+h,cx=0,cz=0,cw=w,cd=d;
            int form=h<26?0:dice.Pick(office?6:5);
            if(office) switch(form)
            {
                case 1:
                {
                    // Steps back twice, always to one side.
                    float lean=dice.Chance(.5f)?1:-1,first=ground.y+h*dice.Between(.42f,.62f),second=ground.y+h*dice.Between(.74f,.88f);
                    Shaft(t,0,0,w,d,low,first);
                    Shaft(t,lean*w*.07f,-d*.05f,w*.80f,d*.86f,first,second,4);
                    cx=lean*w*.14f;cz=-d*.08f;cw=w*.56f;cd=d*.68f;
                    Shaft(t,cx,cz,cw,cd,second,top,8);
                    break;
                }
                case 2:
                    // Corners cut out from top to bottom.
                    Shaft(t,0,0,w,d*.70f,low,top-4);
                    Shaft(t,0,0,w*.70f,d,low,top,4);
                    cw=w*.68f;cd=d*.68f;
                    break;
                case 3:
                {
                    // Two slabs that slide past each other.
                    float high=dice.Between(.76f,.92f);
                    Shaft(t,-w*.26f,d*.05f,w*.48f,d*.90f,low,ground.y+h*high);
                    Shaft(t,w*.26f,-d*.05f,w*.48f,d*.90f,low,top,4);
                    Shaft(t,0,0,w*.10f,d*.66f,low,ground.y+h*(high-.06f),8);
                    cx=w*.26f;cz=-d*.05f;cw=w*.44f;cd=d*.8f;
                    break;
                }
                case 4:
                {
                    // One sloping roof.
                    float slope=Mathf.Min(h*.07f,w*.34f)*(dice.Chance(.5f)?1:-1);
                    Shaft(t,0,0,w,d,low,top-Mathf.Abs(slope),0,slope);
                    cw=0;
                    break;
                }
                case 5:
                    // A broad base below a slim tower.
                    Shaft(t,0,0,w,d,low,ground.y+Mathf.Min(h*.24f,24));
                    cw=w*.74f;cd=d*.78f;cx=(dice.Chance(.5f)?1:-1)*w*.10f;
                    Shaft(t,cx,0,cw,cd,ground.y+Mathf.Min(h*.24f,24),top,4);
                    break;
                default:
                    Shaft(t,0,0,w,d,low,top);
                    break;
            }
            else switch(form)
            {
                case 1:
                    // A cross, the usual plan of a public housing block.
                    Shaft(t,0,0,w,d*.52f,low,top-2);
                    Shaft(t,0,0,w*.50f,d,low,top,4);
                    cw=w*.44f;cd=d*.46f;
                    break;
                case 2:
                {
                    // Bays that stand forward of the wall in pairs.
                    Shaft(t,0,0,w-.02f,d-2.2f,low,top);
                    int ribs=w>19?3:2;
                    for(int i=0;i<ribs;i++)
                        Shaft(t,((i+.5f)/ribs-.5f)*w,0,w/ribs*.62f,d,low,top-3,4);
                    break;
                }
                case 3:
                    // Two wings around a lift core.
                    Shaft(t,-w*.29f,d*.06f,w*.42f,d*.88f,low,top);
                    Shaft(t,w*.29f,-d*.06f,w*.42f,d*.88f,low,top-dice.Pick(4)*2.95f,4);
                    Shaft(t,0,0,w*.18f,d*.52f,low,top+4,8);
                    cw=0;
                    break;
                case 4:
                    Shaft(t,0,0,w,d,low,top-8.8f);
                    cw=w*.72f;cd=d*.72f;
                    Shaft(t,0,-d*.06f,cw,cd,top-8.8f,top,4);
                    break;
                default:
                    Shaft(t,0,0,w,d,low,top);
                    break;
            }
            if(cw>0) Rooftop(t,cx,cz,cw,cd,top,h,office,ref dice);
            var centre=t.Point(cx,(low+top)*.5f,cz);
            TowerLights(centre,face,cw>0?cw:w,top-low,cw>0?cd:d,office);
            if(h>90)
            {
                // Aviation lamps on the masts of the tallest.
                float mast=dice.Between(5,office?26:11);
                var foot=t.Point(cx+cw*.12f,top+3,cz);
                Solid(Steel,foot+Up*(mast*.5f),face,.42f,mast,.42f);
                Solid("FF2B24",foot+Up*(mast+.3f),face,.8f,.8f,.8f,Lit);
            }
        }

        // Plant rooms, tanks and the machines that wash the windows.
        void Rooftop(Plan t,float x,float z,float w,float d,float top,float h,bool office,ref Dice dice)
        {
            const int grey=0x4A5056,pale=0x6C7074;
            void Plant(int rgb,float px,float pz,float pw,float pd,float tall)
            {
                // Code 64 is a plain wall with louvres.
                var s=Paint("FFFFFF",TowerKind);
                s.Box(t.Point(px,top+tall*.5f,pz),t.Face,new Vector3(pw,tall,pd));
                s.Coat(rgb,64);
            }
            float a=dice.Between(.34f,.62f),b=dice.Between(.36f,.62f),tall=office?dice.Between(3.4f,7):dice.Between(2.6f,4.2f);
            float ox=dice.Between(-.16f,.16f)*w,oz=dice.Between(-.16f,.16f)*d;
            Plant(grey,x+ox,z+oz,w*a,d*b,tall);
            if(dice.Chance(.6f)) Plant(pale,x-ox*1.4f+w*.24f,z-oz,w*.18f,d*.24f,2.6f);
            if(!office && dice.Chance(.7f)) Plant(pale,x-w*.30f,z+d*.12f,2.4f,2.4f,3.4f);
            if(!office) return;
            float roll=dice.Next();
            if(roll<.16f)
            {
                // Hidden lamps wash the plant room. Only some towers do this.
                Solid(dice.Chance(.6f)?"FFE2B4":"BFE4FF",t.Point(x+ox,top+.35f,z+oz),t.Face,w*a+.5f,.22f,d*b+.5f,Lit);
            }
            else if(roll<.30f && h>70)
            {
                string tone=dice.Chance(.5f)?"E8F4FF":"FFD9A0";
                for(int side=-1;side<=1;side+=2)
                    Solid(tone,t.Point(x+side*(w*.5f+.02f),top-h*.16f,z+d*.5f+.02f),t.Face,.42f,h*.32f,.42f,Lit);
            }
        }
    }
}
