namespace DeskMate
{
	internal struct HideBeat
	{
		internal readonly int Frame;

		internal readonly double Progress;

		internal readonly bool Click;

		internal HideBeat(int f, double p, bool click = false)
		{
			Frame = f;
			Progress = p;
			Click = click;
		}
	}
}
