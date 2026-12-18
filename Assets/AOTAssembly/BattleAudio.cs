namespace FTProject
{
    // Keep the serialized cue indices in GameAudioCatalog stable.
    public enum SoundCue
    {
        Menu, Prepare, Battle, Pressure, Victory, Defeat, Rating,
        UiClick, UiConfirm, UiBack, UiInvalid, UiToggle,
        TowerSelect, TowerBuild, TowerBuildFail, TowerUpgrade, TowerSell,
        NormalFire, NormalHit, BlastFire, BlastHit, FrostActivate, FrostPulse, FrostLoop,
        LightHit, LightDeath, WingHit, WingDeath, InsectHit, InsectDeath, HeavyHit, HeavyDeath,
        RoundStart, RoundClear, EnemyLeak, LowHp, Pause, Resume, SpeedChange
    }

    public static class BattleSounds
    {
        public static SoundCue Impact(AttackMode mode) =>
            mode == AttackMode.Mortar ? SoundCue.BlastHit : SoundCue.NormalHit;

        public static SoundCue Fire(AttackMode mode)
        {
            switch (mode)
            {
                case AttackMode.Mortar: return SoundCue.BlastFire;
                case AttackMode.Glue: return SoundCue.NormalHit;
                case AttackMode.Tesla: return SoundCue.BlastHit;
                default: return SoundCue.NormalFire;
            }
        }
    }
}

namespace FTProject.AOT
{
    public interface IBattleAudio
    {
        void Play(SoundCue cue);
        void EnemySound(BattleActor actor, bool killed);
        void ForgetEnemy(BattleActor actor);
        void SetState(SoundCue? music, bool paused, bool muted = false);
        void StopEffects();
    }
}
