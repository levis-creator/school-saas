namespace Soma.Modules.Students.Dtos;

// Service-layer transport for streaming a stored photo back to the controller.
// Not serialised — the controller turns it into a FileStreamResult. Caller
// owns Content and must dispose it (the FileStreamResult does so).
public sealed record StudentPhotoFile(Stream Content, string ContentType);
