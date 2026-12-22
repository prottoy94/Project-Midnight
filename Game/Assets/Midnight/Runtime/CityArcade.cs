using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // A single batch for the trim, enamel and lit panes of each road.
        // The signboard artwork is built from flat strokes facing both directions.
        void StreetBlade(Vector3 origin,Vector3 f,Vector3 outwards,int design,string lit)
        {
            Solid(Wall,origin,f,5.45f,9.2f,.52f);
            Solid(lit,origin-outwards*2.67f,f,.18f,9.2f,.57f,6);
            Solid(Steel,origin+Up*4.9f+outwards*1.5f,f,.36f,1,.26f);
            Lamps.Glow(origin-outwards*1.4f-Up*2,lit,15,25);
            for(int side=-1;side<=1;side+=2)
            {
                var face=f*side;
                var r=Vector3.Cross(face,Up);
                var centre=origin+face*.29f;
                Vector3 At(float x,float y)=>centre+r*x+Up*y;
                void Stroke(float x1,float y1,float x2,float y2,string colour,float width=.11f)
                {
                    var a=At(x1,y1);var b=At(x2,y2);
                    var d=Vector3.Cross(face,(b-a).normalized)*width;
                    Paint(colour,6).Quad(a-d,a+d,b+d,b-d,true);
                }
                Stroke(-2.45f,4.3f,2.45f,4.3f,lit);
                Stroke(-2.45f,-4.26f,2.45f,-4.26f,lit);
                if(design==0)
                {
                    // Noodle bowl and steam.
                    Stroke(-2.1f,.9f,2.1f,.9f,Honey,.16f);
                    Stroke(-2,.8f,-1,-.7f,lit);Stroke(2,.8f,1,-.7f,lit);
                    Stroke(-1,-.7f,1,-.7f,lit);
                    for(int i=-1;i<=1;i++)
                    {
                        Stroke(i,1.5f,i+.26f,2.4f,Ice);
                        Stroke(i+.26f,2.4f,i,3.3f,Ice);
                    }
                }
                else if(design==1)
                {
                    Hoop(At(0,1.12f),r,1.77f,.2f,lit,24);
                    Hoop(At(0,1.12f),r,.68f,.29f,Honey,16);
                    Stroke(.6f,2.15f,1.15f,2.49f,Ice);
                    Stroke(.85f,1.88f,1.34f,2.18f,Ice);
                }
                else if(design==2)
                {
                    Stroke(-1.9f,-.5f,-.5f,2.6f,lit,.2f);
                    Stroke(-.5f,2.6f,.94f,-.5f,lit,.2f);
                    Stroke(-.19f,.18f,1.23f,2.7f,Ice,.15f);
                    Stroke(1.23f,2.7f,2.16f,.65f,Ice,.15f);
                }
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        float y=3-j*1.3f;
                        Stroke(-1.95f,y,0,y-.86f,lit,.19f);
                        Stroke(0,y-.86f,1.95f,y,lit,.19f);
                    }
                }
                string word=design==0?"RAMEN":design==1?"VINYL":design==2?"RIDGE":"METRO";
                Sign(word,At(0,-2.52f)+face*.16f,face,.152f,Ice);
            }
        }

        void Cedar(Vector3 root,Vector3 f,float size)
        {
            Solid("44303B",root+Up*2,f,.57f,4,.57f);
            for(int j=0;j<3;j++)
            {
                float span=size*(.72f-.124f*j);
                Tier(root+Up*(1.8f+j*size*.44f),f,span,.12f,size*1.09f,6,j==1?"143D43":"18505A");
            }
        }
    }
}
