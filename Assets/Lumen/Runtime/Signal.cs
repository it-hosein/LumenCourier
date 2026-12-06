namespace Lumen
{
    public sealed class Signal : Interactable
    {
        public override void Collect(RunDirector director) => director.CollectSignal();
    }
}
