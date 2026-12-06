namespace Lumen
{
    public sealed class HeartCell : Interactable
    {
        public override void Collect(RunDirector director) => director.CollectHeart();
    }
}
