namespace ESoft.SignalR.API.Contracts.V1;

public sealed record UploadStatusResponse(string Status);

public sealed record UploadResponse(
    string FileName,
    long Length,
    string Status);
