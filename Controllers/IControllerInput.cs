using System;
using System.Threading;
using System.Threading.Tasks;

namespace StickLab;

public interface IControllerInput : IDisposable
{
    int ReportLength { get; }
    ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken);
}