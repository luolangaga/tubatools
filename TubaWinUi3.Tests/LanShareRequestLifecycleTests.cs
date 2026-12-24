using Microsoft.AspNetCore.Http;
using System.Reflection;
using System.Text;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

// HttpContext only: never bind a port or create/read a user TLS identity.
public sealed class LanShareRequestLifecycleTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "TubaLanRequestMock-" + Guid.NewGuid().ToString("N"));
    private static readonly FieldInfo ShareField = typeof(LanFileShareService).GetField("_shareDir", BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly FieldInfo TokenField = typeof(LanFileShareService).GetField("_accessToken", BindingFlags.NonPublic | BindingFlags.Static)!;
    private readonly object? _oldRoot = ShareField.GetValue(null), _oldToken = TokenField.GetValue(null);
    private readonly Func<long>? _oldSpace = LanFileShareService.AvailableSpaceForTests;
    private static readonly string Token = new('a',64);

    public LanShareRequestLifecycleTests()
    {
        Directory.CreateDirectory(_root);
        ShareField.SetValue(null,_root);
        TokenField.SetValue(null,Token);
        LanFileShareService.AvailableSpaceForTests = () => 100L << 30;
    }

    private static DefaultHttpContext Request(string path, string method, bool authenticated = true, Stream? body = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("127.0.0.1",18080);
        context.Request.Path = path;
        context.Request.Method = method;
        context.Request.Body = body ?? new MemoryStream();
        context.Response.Body = new MemoryStream();
        if (authenticated) context.Request.Headers.Cookie = "__Host-tuba-share=" + Token;
        return context;
    }

    [Fact]
    public async Task StopRevokesTheSessionImmediatelyBeforeAnyListenerCleanup()
    {
        var session = Request("/api/session","POST",false,
            new MemoryStream(Encoding.UTF8.GetBytes("{\"token\":\"" + Token + "\"}")));
        await LanFileShareService.HandleRequest(session);
        Assert.Equal(200,session.Response.StatusCode);
        var cookie = session.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        Assert.Contains("secure",cookie);
        Assert.Contains("httponly",cookie);
        Assert.Contains("samesite=strict",cookie);
        var stop = LanFileShareService.StopAsync(); // no listener in this test
        Assert.False(LanFileShareService.IsAuthorizedToken(Token));
        var get = Request("/api/files","GET");
        await LanFileShareService.HandleRequest(get);
        Assert.Equal(401,get.Response.StatusCode);
        await stop;
    }

    [Fact]
    public async Task UnsafeOriginAndTraversalRemainForbidden()
    {
        var foreign = Request("/api/clear","DELETE");
        foreign.Request.Headers.Origin = "https://invalid.example";
        await LanFileShareService.HandleRequest(foreign);
        Assert.Equal(403,foreign.Response.StatusCode);
        var traversal = Request("/download/..%5Cout.txt","GET");
        await LanFileShareService.HandleRequest(traversal);
        Assert.Equal(403,traversal.Response.StatusCode);
    }

    private sealed class PartialBody : Stream
    {
        private bool _first = true;
        internal readonly TaskCompletionSource Waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken cancellationToken = default)
        {
            if (_first)
            {
                _first = false;
                new byte[] {1,2,3,4}.AsMemory().CopyTo(buffer);
                return 4;
            }
            Waiting.TrySetResult();
            await Task.Delay(Timeout.Infinite,cancellationToken);
            return 0;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer,int offset,int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task CancelledTransferDeletesPartialUploadWithoutCommittingFile()
    {
        using var body = new PartialBody();
        using var cancellation = new CancellationTokenSource();
        var context = Request("/api/upload","POST",body:body);
        context.Request.ContentType = "application/octet-stream";
        context.Request.Headers["X-File-Name"] = "mock.bin";
        context.RequestAborted = cancellation.Token;
        var upload = LanFileShareService.HandleRequest(context);
        await body.Waiting.Task.WaitAsync(TimeSpan.FromSeconds(3));
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => upload.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    public void Dispose()
    {
        ShareField.SetValue(null,_oldRoot);
        TokenField.SetValue(null,_oldToken);
        LanFileShareService.AvailableSpaceForTests = _oldSpace;
        if (Directory.Exists(_root)) SafeSharePath.DeleteTree(_root);
    }
}
