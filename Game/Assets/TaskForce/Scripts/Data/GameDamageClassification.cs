namespace TaskForce.Rts
{
    internal enum GameDamageType { None, Physical, Explosive, Fire, Energy, Infection, Bleeding, Environmental }
    internal enum GameDamageSource { Unspecified, BasicAttack, Skill, Item, Installation, Monster, Environment, Status }
    internal enum GameDamageApplication { Unspecified, Instant, Sustained }
    internal enum GameDamageShape { Unspecified, Single, Area }
    internal enum GameDamagePolicy { Unspecified, Standard, FixedArea, DirectHealth }

    // Definition metadata only. A null type means the mapping awaits approval, distinct from None.
    internal readonly struct GameDamageClassification
    {
        internal GameDamageType? Type { get; }
        internal GameDamageSource Source { get; }
        internal GameDamageApplication Application { get; }
        internal GameDamageShape Shape { get; }
        internal GameDamagePolicy Policy { get; }

        internal GameDamageClassification(GameDamageType? type, GameDamageSource source = GameDamageSource.Unspecified,
            GameDamageApplication application = GameDamageApplication.Unspecified,
            GameDamageShape shape = GameDamageShape.Unspecified, GameDamagePolicy policy = GameDamagePolicy.Unspecified)
        {
            Type = type;
            Source = source;
            Application = application;
            Shape = shape;
            Policy = policy;
        }

        internal static readonly GameDamageClassification NonDamaging = new(GameDamageType.None);
        internal static readonly GameDamageClassification SustainedSkillRecovery = new(GameDamageType.None,
            GameDamageSource.Skill, GameDamageApplication.Sustained, GameDamageShape.Single);
        internal static readonly GameDamageClassification BasicPhysical = new(GameDamageType.Physical,
            GameDamageSource.BasicAttack, GameDamageApplication.Instant, GameDamageShape.Single, GameDamagePolicy.Standard);
    }
}
