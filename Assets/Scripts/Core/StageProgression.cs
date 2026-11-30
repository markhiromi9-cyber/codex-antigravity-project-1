namespace CrimsonKagura
{
    public enum Stage { Path, PathBlessing, Court, CourtBlessing, Altar, Cleared }
    public sealed class StageProgression
    {
        public Stage Area { get; private set; }
        public int Wave { get; private set; }
        public void ClearWave()
        {
            if (Area == Stage.Path && ++Wave == 2) Area = Stage.PathBlessing;
            else if (Area == Stage.Court && ++Wave == 3) Area = Stage.CourtBlessing;
            else if (Area == Stage.Altar) Area = Stage.Cleared;
        }
        public void Choose()
        {
            if (Area == Stage.PathBlessing) Area = Stage.Court;
            else if (Area == Stage.CourtBlessing) Area = Stage.Altar;
            else return;
            Wave = 0;
        }
    }
}
