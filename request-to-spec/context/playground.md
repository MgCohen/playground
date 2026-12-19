# Repository: playground (spikes; session orchestrator, C# and TypeScript)

## Module catalog

| ID | Path | Content |
|---|---|---|
| orch-cli | session-orchestrator/src/Orchestrator.Cli | The orch CLI; one switch for all commands |
| orch-supervisor | session-orchestrator/src/Orchestrator.Supervisor | Supervisor process on port 7777; turns and checks for children |
| orch-store | session-orchestrator/src/Orchestrator.Store | Local folder store and event stream |
| orch-core | session-orchestrator/src/Orchestrator.Core | Session model, parent-child messages, policy |
| orch-tray | session-orchestrator/src/Orchestrator.Tray | Windows tray app with WebView2 |
| orch-web | session-orchestrator/src/Orchestrator.Web | Web pages of the tray |
| orch-providers | session-orchestrator/src/Orchestrator.Providers | Claude session providers |
| orch-plugin | session-orchestrator/plugin | Claude Code plugin and hooks |
| block-store | block-store/ | Notion-like store spike |
| doc-kit | doc-kit/ | Document block look spike |
| pattern-engine | pattern-engine/ | Pattern engine |
