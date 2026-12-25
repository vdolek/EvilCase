using EvilBrains.Logging.Contract;
using Microsoft.AspNetCore.Http;

namespace EvilBrains.Logging.AspNetCore;

public interface IClientLogWriter
{
    /// <summary>
    /// An entry without identifiers of its own takes those of the upload.
    /// </summary>
    public Task Write(ClientLogBatch batch, HttpContext upload);
}
