using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            const int Lacquer=0xBD3026,Canvas=0xFFE2AA,Leaf=0x4C9957;

            // Distinctive, two-sided pictograms above the far end of each row.
            // Keep both posts outside the balcony rail and below the wiring.
            void Badge()
            {
                float sign=seed%2==0?-1:1;
                float x=lot.Width*.273f*sign;
                float y=6.33f+seed%3*.27f;
                int icon=lot.Style==MarketStyle.Station?3:lot.Style==MarketStyle.Hotel?2:
                    lot.Style==MarketStyle.TeaHouse?1:lot.Style==MarketStyle.Workshops?0:4;
                int colour=icon==0?0xFA4F95:icon==1?0xFF6823:icon==2?0x78BBFF:icon==3?Jade:0xFF8AB4;
                for(int j=-1;j<=1;j+=2)
                {
                    Box(Iron,Alloy,x,y+.76f*j,.19f,.145f,.12f,2.76f);
                    Box(Bronze,Alloy,x,y+.76f*j,.88f,.27f,.36f,.16f,true);
                    Box(colour,Light,x,y+1.113f*j,2.12f,.23f,.048f,2.24f);
                    Panel(shell,At(x+.117f*j,y,2.12f),lot.Across*j,2.15f,2.15f,colour,Icon,icon);
                }
                Box(Ink,Alloy,x,y,2.12f,.205f,2.22f,2.22f);
                Box(colour,Light,x,y,3.24f,.074f,2.12f,.035f);
            }

            void ShopDetails(float x,float width,int k,int j,bool closed,bool diner,bool transit,int accent)
            {
                float right=x+width*.5f;
                float stand=right-1.19f;
                // The entrance and hanging curtains occupy the left of each bay.
                if(closed)
                {
                    Pane(x-.58f,1.61f,.036f,.74f,1.1f,0xE25D3B,Poster,k);
                    Pane(x+.14f,1.67f,.038f,.57f,.86f,Jade,Poster,k+41);
                    if(k%2==0) Bicycle(stand-.43f,.98f,.215f,accent);
                    else Parcels(stand,1.05f);
                    return;
                }
                if(transit)
                {
                    if(j==1)
                    {
                        Box(Iron,Alloy,x,1.53f,1.85f,2.85f,2.67f,.34f);
                        for(int t=-1;t<=1;t++)
                            Pane(x+t*.89f,1.62f,2.047f,.82f,1.95f,t==0?Jade:Amber,Poster,k+t);
                        Box(Jade,Light,x,2.75f,2.045f,2.6f,.066f,.083f);
                    }
                    else Vending(stand,1.08f,k);
                    return;
                }

                if(diner) Counter(stand-.36f,1.21f,k);
                else if((seed+j)%4==1) Vending(stand,.99f,k);
                else if((seed+j)%4==2) DisplayRack(stand,1.2f,k);
                else if((seed+j)%4==3) Planter(stand,1.33f,.215f,k);
                else if(j==0 || j==2) Bicycle(stand-.51f,1.14f,.215f,accent);

                if((k+j/2)%5==1 || diner)
                {
                    float fx=right-.41f;
                    int fabric=diner?Lacquer:k%2==0?0x1E6566:0x344578;
                    Box(Bronze,Alloy,fx,2.73f,2.511f,.89f,.053f,.058f);
                    Box(fabric,Timber,fx,1.925f,2.546f,.697f,1.56f,.046f);
                    Box(Canvas,Tile,fx,1.24f,2.58f,.68f,.067f,.021f);
                    Glyph(At(fx,2.19f,2.586f),lot.Face,diner?'食':k%2==0?'茶':'花',.532f,Cream);
                    for(int t=-2;t<=2;t++)
                        Box(fabric,Timber,fx+t*.136f,1.018f,2.548f,.121f,.26f,.034f,true);
                    Panel(shell,At(fx,1.591f,2.589f),lot.Face,.404f,.404f,Amber,Icon,diner?1:4);
                }
                else if(k%4==0)
                {
                    float a=stand-.036f;
                    Box(Oak,Timber,a,.812f,2.64f,.737f,1.19f,.117f);
                    Pane(a,.862f,2.71f,.636f,.922f,accent,Menu,k);
                    Rod(trim,At(a-.29f,1.38f,2.64f),At(a-.29f,.22f,2.21f),.073f,Oak,Timber);
                    Rod(trim,At(a+.29f,1.38f,2.64f),At(a+.29f,.22f,2.21f),.073f,Oak,Timber);
                }
            }

            void Vending(float x,float z,int k)
            {
                int paint=k%3==0?0xA8B6AE:k%3==1?0x26718E:0xD42F32;
                Box(Ink,Alloy,x,.30f,z,1.12f,.175f,.71f);
                Box(paint,Alloy,x,1.263f,z,1.18f,1.817f,.8f);
                Box(0x212835,Alloy,x,1.641f,z+.404f,1.104f,.948f,.05f);
                Pane(x,1.64f,z+.443f,1.02f,.859f,Cream,Bottles,k);
                Pane(x-.06f,.577f,z+.414f,.78f,.186f,Ink,Alloy);
                Pane(x+.372f,.95f,z+.416f,.315f,.326f,Ink,Alloy);
                Pane(x-.243f,.95f,z+.416f,.516f,.314f,0xFCA557,Poster,k);
                Box(Cream,Light,x,2.104f,z+.458f,1.08f,.036f,.039f,true);
                Box(Jade,Light,x+.38f,1.02f,z+.433f,.21f,.048f,.018f,true);
                Box(Iron,Alloy,x+.38f,.897f,z+.433f,.179f,.048f,.042f,true);
            }

            void DisplayRack(float x,float z,int k)
            {
                Box(Oak,Timber,x,.83f,z,1.66f,1.22f,.56f);
                for(int j=0;j<2;j++)
                {
                    Box(Bronze,Alloy,x,.454f+j*.54f,z+.307f,1.708f,.091f,.174f);
                    for(int t=-2;t<=2;t++)
                        Panel(trim,At(x+t*.311f,.701f+j*.542f,z+.303f),lot.Face,.297f,.411f,
                            Lightbox[(k+t+3+j)%5],Poster,k+j*5+t);
                }
            }

            void Counter(float x,float z,int k)
            {
                Box(Oak,Timber,x,.727f,z,2.44f,1.025f,.68f);
                Box(0xECA65C,Timber,x,1.262f,z,2.59f,.113f,.812f);
                Box(Ink,Alloy,x,.85f,z+.36f,1.92f,.59f,.068f);
                LettersOn(At(x,.873f,z+.416f),lot.Face,k%2==0?"SUSHI":"UDON",.053f,Cream);
                for(int s=-1;s<=1;s+=2)
                {
                    float px=x+s*.62f;
                    Box(Ink,Alloy,px,.536f,z+.841f,.105f,.647f,.105f,true);
                    Box(Iron,Alloy,px,.261f,z+.841f,.321f,.09f,.32f,true);
                    Box(Lacquer,Timber,px,.873f,z+.841f,.399f,.122f,.398f,true);
                    Box(0xE1B195,Timber,px,1.365f,z,.57f,.091f,.41f,true);
                    Box(Iron,Alloy,px,1.455f,z,.45f,.084f,.287f,true);
                }
                Box(Ink,Alloy,x,1.59f,z,.47f,.574f,.056f,true);
                Panel(trim,At(x,1.59f,z+.042f),lot.Face,.43f,.52f,Amber,Menu,k);
            }

            void Parcels(float x,float z)
            {
                for(int j=0;j<3;j++)
                {
                    float px=x+(j==1?-.64f:0);
                    float py=.49f+(j==2?.559f:0);
                    Box(j==0?0x815138:0xC59057,Timber,px,py,z,.58f,.55f,.58f,true);
                    Box(0xF2CB94,Tile,px,py,z,.12f,.558f,.589f,true);
                    Panel(trim,At(px+.157f,py+.072f,z+.301f),lot.Face,.13f,.113f,Canvas,Tile);
                }
            }
        }
    }
}
