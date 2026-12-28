using System;

namespace TaskForce.Rts
{
    internal enum SceneLightLevel { Normal, Soft, Bright }
    internal enum CameraAxis { Pan, Tilt, Zoom }

    [Serializable]
    internal struct CameraSceneOptions
    {
        internal const int Minimum = 50, Maximum = 150, Step = 10;
        public int panPercent, tiltPercent, zoomPercent;
        public SceneLightLevel daylight;

        internal static CameraSceneOptions Defaults => new()
        {
            panPercent = 100, tiltPercent = 100, zoomPercent = 100
        };

        internal CameraSceneOptions Normalized() => new()
        {
            panPercent = ValidPercent(panPercent),
            tiltPercent = ValidPercent(tiltPercent),
            zoomPercent = ValidPercent(zoomPercent),
            daylight = Enum.IsDefined(typeof(SceneLightLevel), daylight) ? daylight : SceneLightLevel.Normal
        };

        private static int ValidPercent(int value) => value is >= Minimum and <= Maximum && value % Step == 0 ? value : 100;

        internal int Percent(CameraAxis axis) => axis switch
        {
            CameraAxis.Pan => panPercent,
            CameraAxis.Tilt => tiltPercent,
            _ => zoomPercent
        };

        internal CameraSceneOptions Adjust(CameraAxis axis, int direction)
        {
            var adjusted = this;
            int value = Math.Clamp(Percent(axis) + Math.Sign(direction) * Step, Minimum, Maximum);
            switch (axis)
            {
                case CameraAxis.Pan: adjusted.panPercent = value; break;
                case CameraAxis.Tilt: adjusted.tiltPercent = value; break;
                case CameraAxis.Zoom: adjusted.zoomPercent = value; break;
            }
            return adjusted;
        }

        internal float PanMultiplier => panPercent / 100f;
        internal float TiltMultiplier => tiltPercent / 100f;
        internal float ZoomMultiplier => zoomPercent / 100f;
        internal float LightMultiplier => daylight switch
        {
            SceneLightLevel.Soft => .75f,
            SceneLightLevel.Bright => 1.25f,
            _ => 1
        };
    }
}
