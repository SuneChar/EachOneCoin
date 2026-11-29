using QFramework;

namespace EachOneCoin
{
    public sealed class GameArchitecture : Architecture<GameArchitecture>
    {
        protected override void Init()
        {
            this.RegisterModel<MatchSessionModel>(new MatchSessionModel());
            this.RegisterModel<ProgressionModel>(new ProgressionModel());
            this.RegisterSystem<MatchSystem>(new MatchSystem());
            this.RegisterSystem<ProgressionSystem>(new ProgressionSystem());
        }
    }
}
