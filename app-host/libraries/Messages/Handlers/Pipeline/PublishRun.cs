namespace Messages.Handlers;

using Messages.Contracts;

sealed class PublishRun(Envelope envelope) {
    internal Envelope Envelope => envelope;

    internal IMessageResult? Response { get; private set; }

    internal Error? FirstError { get; private set; }

    internal bool OfResponder { get; private set; }

    internal void Responded(IMessageResult? response, bool ofResponder) {
        Response = response;
        OfResponder = ofResponder;
    }

    internal void Fail(Error error) => FirstError ??= error;
}
