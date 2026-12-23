using NightscoutClientDotNet.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NightscoutClientDotNet.Interfaces
{
    public interface INightscoutRestApiClient : IDisposable
    {
        Task<IReadOnlyList<Entry>> GetEntriesAsync(string? query = null, int count = 10, CancellationToken cancellationToken = default);

        Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Treatment>> GetTreatmentsAsync(string? query = null, int count = 10, CancellationToken cancellationToken = default);

        Task<Entry> CreateEntryAsync(Entry entry, CancellationToken cancellationToken = default);
    }
}
