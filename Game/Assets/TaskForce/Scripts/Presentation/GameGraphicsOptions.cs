using System;

namespace TaskForce.Rts
{
    internal enum GraphicsPreset { Normal, Low, High, Ultra }
    internal enum GameShadows { Normal, Off, Low, High, Ultra }
    internal enum GameFrameLimit { Unlimited, Fps30 = 30, Fps60 = 60, Fps120 = 120 }

    [Serializable]
    internal struct GameGraphicsOptions
    {
        public GraphicsPreset preset;
        public GameShadows shadows;
        public GameFrameLimit frameLimit;
        public bool vSync;

        internal bool Valid => Enum.IsDefined(typeof(GraphicsPreset), preset) &&
            Enum.IsDefined(typeof(GameShadows), shadows) && Enum.IsDefined(typeof(GameFrameLimit), frameLimit);

        internal void SelectPreset(GraphicsPreset selection)
        {
            preset = selection;
            shadows = selection switch
            {
                GraphicsPreset.Low => GameShadows.Low,
                GraphicsPreset.High => GameShadows.High,
                GraphicsPreset.Ultra => GameShadows.Ultra,
                _ => GameShadows.Normal
            };
        }

        internal float RenderScale => preset switch
        {
            GraphicsPreset.Low => .75f,
            GraphicsPreset.High => 1.1f,
            GraphicsPreset.Ultra => 1.25f,
            _ => 1
        };

        internal float ShadowDistance => shadows switch
        {
            GameShadows.Off => 0,
            GameShadows.Low => 25,
            GameShadows.High => 250,
            GameShadows.Ultra => 450,
            _ => 50
        };

        internal int VSyncCount => vSync ? 1 : 0;
        internal int TargetFrameRate => vSync || frameLimit == GameFrameLimit.Unlimited ? -1 : (int)frameLimit;
    }
}
