namespace Messages.Handlers;


sealed class BusSettings {
    internal ThrowStop ThrowStop { get; set; } = ThrowStop.Handler;

    internal PipelineDefinition? DefaultPipeline { get; set; }

    internal bool WithoutDefaultPipeline { get; set; }

    internal PipelineDefinition Fallback() =>
        WithoutDefaultPipeline ? PipelineDefinition.Default() with { Removed = true }
        : DefaultPipeline ?? PipelineDefinition.Default();
}
