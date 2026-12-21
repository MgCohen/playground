namespace AppHosting;

public interface IAfterCall {
    ValueTask AfterAsync(Envelope envelope, IMessageResult result);
}
