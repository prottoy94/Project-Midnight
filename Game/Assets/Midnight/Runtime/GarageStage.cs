using UnityEngine;

namespace Midnight
{
    // The garage turntable and its camera. Each part has a view that shows it on the car.
    public sealed partial class QuayRace
    {
        readonly struct Shot
        {
            // Focus is in metres from the middle of the car at floor level. Turn is where the
            // table stops. Across and Down place the focus on the 1280 by 720 sheet.
            public readonly Vector3 Focus;
            public readonly float Turn,Far,Round,Tilt,Across,Down;
            public Shot(float x,float y,float z,float turn,float far,float round,float tilt,float across,float down)
            { Focus=new Vector3(x,y,z);Turn=turn;Far=far;Round=round;Tilt=tilt;Across=across;Down=down; }
            public static Shot Between(in Shot a,in Shot b,float t)
            {
                var p=Vector3.Lerp(a.Focus,b.Focus,t);
                return new Shot(p.x,p.y,p.z,b.Turn,Mathf.Lerp(a.Far,b.Far,t),Mathf.Lerp(a.Round,b.Round,t),
                    Mathf.Lerp(a.Tilt,b.Tilt,t),Mathf.Lerp(a.Across,b.Across,t),Mathf.Lerp(a.Down,b.Down,t));
            }
        }
        // The garage opens to the east. The bay of a shop faces its junction.
        Vector3 Plate=>shop!=null?shop.At:QuayStreets.Bay;
        float StandTurn=>shop!=null?Vector3.SignedAngle(Vector3.right,shop.Face,Vector3.up):0;
        const float Welcome=42;
        static readonly Shot Whole=new Shot(0,.6f,0,Welcome,6.0f,18,8,206,-74);
        static readonly Shot[] Views={
            new Shot(.8f,.40f,1.30f,34,2.6f,10,7,52,-96),      // Tyres
            new Shot(.8f,.36f,1.34f,12,1.75f,6,4,52,-96),       // Brakes
            new Shot(0,.70f,1.50f,62,3.4f,12,20,52,-90),        // Engine
            new Shot(.3f,.46f,1.0f,48,4.0f,14,2,40,-84),      // Suspension
            new Shot(.2f,.42f,-2.0f,-58,2.9f,-6,6,52,-96),        // Boost
            new Shot(0,.62f,0,46,5.4f,18,9,212,-90),            // Paint
            new Shot(.8f,.42f,0,8,4.5f,8,4,212,-90),            // Wheels
            new Shot(0,.42f,0,30,5.2f,14,3,212,-84),            // Underglow
            new Shot(0,.90f,-1.7f,-46,4.2f,-8,13,52,-90),       // Rear aero
            new Shot(0,.62f,0,38,5.0f,20,11,212,-90),           // Finish
            new Shot(.8f,.42f,0,8,4.5f,8,4,212,-90),            // Wheel design
            new Shot(.1f,.30f,1.75f,58,3.5f,12,6,52,-90),       // Front
            new Shot(.6f,.30f,.1f,24,4.1f,10,5,212,-90),        // Side skirts
            new Shot(0,.55f,.2f,44,5.6f,20,29,212,-90),         // Livery
            new Shot(0,.55f,.2f,44,5.6f,20,29,212,-90),         // Livery colour
            new Shot(0,.60f,0,Welcome,7.6f,18,8,52,-84)};       // Weight
        // Six cars and their figures need more of the sheet, so the camera steps back.
        static readonly Shot Lined=new Shot(0,.60f,0,Welcome,7.9f,18,8,52,-84);
        Shot shot;
        float table=Welcome;
        bool framed;
        Shot Wanted=>stage!=Stage.Workshop?Whole:showCars?Lined:Views[slot];
        bool OnShow=>stage!=Stage.Workshop || showCars;

        void StageStep(float dt)
        {
            // The car turns slowly on show. Reduced motion and picture checks keep it still.
            bool spin=OnShow && !Sign.Instant && !Preferences.still && !Preferences.steady;
            if(spin) table=Mathf.Repeat(table+9*dt,360);
            else table=Sign.Instant?Wanted.Turn:Mathf.LerpAngle(table,Wanted.Turn,1-Mathf.Exp(-3.6f*dt));
            player.Present(Plate,table+StandTurn,dt);
        }

        void StageCamera()
        {
            shot=Sign.Instant || !framed?Wanted:Shot.Between(shot,Wanted,1-Mathf.Exp(-4.2f*Time.unscaledDeltaTime));
            framed=true;
            var view=GetComponent<Camera>();
            var focus=Plate+Quaternion.Euler(0,player.transform.eulerAngles.y,0)*shot.Focus;
            float round=shot.Round*Mathf.Deg2Rad,tilt=shot.Tilt*Mathf.Deg2Rad;
            var away=new Vector3(Mathf.Cos(tilt)*Mathf.Cos(round),Mathf.Sin(tilt),Mathf.Cos(tilt)*Mathf.Sin(round));
            away=Quaternion.Euler(0,StandTurn,0)*away;
            var look=Quaternion.LookRotation(-away);
            // Slide the camera instead of turning it, so the car stays upright beside the panels.
            float unit=2*Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad)*shot.Far/Screen.height*
                Mathf.Min(Screen.width/1280f,Screen.height/720f);
            transform.SetPositionAndRotation(focus+away*shot.Far+look*new Vector3(-shot.Across*unit,shot.Down*unit,0),look);
        }
    }
}
