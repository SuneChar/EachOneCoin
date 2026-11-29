namespace EachOneCoin
{
    public interface IProgressionStorage
    {
        bool TryLoad(out ProgressionSaveData data);
        void Save(ProgressionSaveData data);
        void Clear();
    }
}
