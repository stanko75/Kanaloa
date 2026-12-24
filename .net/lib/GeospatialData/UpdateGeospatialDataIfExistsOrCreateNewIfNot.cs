using Common;
using Microsoft.Extensions.DependencyInjection;

namespace GeospatialData;

public class UpdateGeospatialDataIfExistsOrCreateNewIfNot(
    [FromKeyedServices("UpdateGeospatialData")]
    ICommandHandlerAsync<UpdateGeospatialDataIfExistsOrCreateNewIfNotCommand> updateGeospatialData,

    [FromKeyedServices("CreateGeospatialData")]
    ICommandHandlerAsync<UpdateGeospatialDataIfExistsOrCreateNewIfNotCommand> createGeospatialData)
    : ICommandHandlerAsync<UpdateGeospatialDataIfExistsOrCreateNewIfNotCommand>
{
    public async Task Execute(UpdateGeospatialDataIfExistsOrCreateNewIfNotCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.Coordinates))
            throw new Exception("Coordinates cannot be empty!");

        // Serialize concurrent requests per file: otherwise parallel read-modify-write
        // (or exists-check followed by create) corrupts or loses data.
        var fileLock = FileLocks.GetOrAdd(Path.GetFullPath(command.GeospatialDataFileName), _ => new SemaphoreSlim(1, 1));
        await fileLock.WaitAsync();
        try
        {
            if (File.Exists(command.GeospatialDataFileName))
            {
                await updateGeospatialData.Execute(command);
            }
            else
            {
                await createGeospatialData.Execute(command);
            }
        }
        finally
        {
            fileLock.Release();
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> FileLocks =
        new(StringComparer.OrdinalIgnoreCase);
}