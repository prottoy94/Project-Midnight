using System;

namespace Midnight
{
    public readonly struct DriverCommand
    {
        public readonly float Steer, Forward, Back;
        public readonly bool Handbrake, Boost;
        public DriverCommand(float steer, float forward, float back, bool handbrake = false, bool boost = false)
        {
            Steer = Math.Clamp(steer, -1f, 1f);
            Forward = Math.Clamp(forward, 0f, 1f);
            Back = Math.Clamp(back, 0f, 1f);
            Handbrake = handbrake;
            Boost = boost;
        }
    }

    // Called once per physics step. Positive speed is forward in chassis space.
    public sealed class DriveModel
    {
        public int Gear { get; private set; } = 1;
        public float Steering { get; private set; }
        public float Drive { get; private set; }
        public float Brake { get; private set; }
        float reverseTimer;
        // How far through the current gear the car is, for the gauge. Zero at the lower
        // change, one at the upper change.
        public float Rev(float speed)
        {
            speed=Math.Abs(speed);
            if(Gear<0) return Math.Clamp(speed/11f,0f,1f);
            float low=Gear>1?Shift[Gear-1]:0,high=Gear<6?Shift[Gear]:62;
            return Math.Clamp((speed-low)/(high-low),0f,1f);
        }
        static readonly float[] Shift = { 0, 12, 21, 31, 42, 54 };
        static readonly float[] Ratios = { 0, 1, .83f, .67f, .54f, .44f, .36f };

        public void Step(DriverCommand input, float speed, float dt)
        {
            float limit = 1f / (1f + .0018f * speed * speed);
            float delta = input.Steer * limit - Steering;
            Steering += Math.Clamp(delta, -3f * dt, 3f * dt);
            bool back = input.Back > .05f && input.Forward < .05f;
            reverseTimer = back && Math.Abs(speed) < .45f ? reverseTimer + dt : 0;
            if (reverseTimer >= .35f) Gear = -1;
            if (Gear < 0 && (!back && speed >= -.45f || speed > .6f)) Gear = 1;
            if (Gear > 0)
            {
                if (Gear < 6 && speed > Shift[Gear]) Gear++;
                else if (Gear > 1 && speed < Shift[Gear - 1] - 2f) Gear--;
            }
            bool reverse = Gear < 0;
            Brake = reverse ? input.Forward : input.Back;
            if (reverse && speed > .45f) Brake = input.Back;
            if (!reverse && speed < -.45f) Brake = Math.Max(input.Back, input.Forward);
            Drive = Brake > .01f ? 0f :
                reverse ? (speed > -11f ? -.62f * input.Back : 0f)
                        : (speed < 62f ? input.Forward * Ratios[Gear] : 0f);
        }
    }
}
