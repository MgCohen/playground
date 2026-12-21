namespace Messages.Handlers;

readonly record struct HandlerKey(Type Handler, Type Message);
