namespace StickLab;

public interface IControllerAdapter
{
    string Model { get; }
    string Profile { get; }
    string Connection { get; }
    int ReportLength { get; }
    int PayloadLength { get; }
    IControllerInput OpenInput(string path) => new HidControllerInput(path, ReportLength);
    bool Matches(string path);
    bool IsValidReport(byte[] report, int count);
    ControllerState DecodeReport(byte[] report);
    void WritePayload(byte[] report, byte[] payload, ControllerState output);
}