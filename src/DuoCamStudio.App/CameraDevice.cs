namespace DuoCamStudio.App;

public sealed record CameraDevice(int Index, string Name)
{
    public override string ToString() => Name;
}
