using System.Text.Json;

namespace Orchestrator.Store;

/// <summary>The open PRs of a session on the git host. A PR that a session opened outside orch is not in its stack.</summary>
public interface IPullRequests
{
    /// <summary>
    /// The count of open PRs whose head is the branch of the worktree in <paramref name="cwd"/> or <paramref name="branch"/>.
    /// Null: the host gave no answer.
    /// </summary>
    int? OpenCount(string? cwd, string? branch);
}

/// <summary>The GitHub CLI: <c>gh pr list --head &lt;branch&gt; --state open</c> in the worktree of the session.</summary>
public sealed class GhPullRequests : IPullRequests
{
    public int? OpenCount(string? cwd, string? branch)
    {
        if (cwd is null || !Directory.Exists(cwd)) return null;
        try
        {
            var shell = new Shell(cwd);
            if (!shell.HasGitHubRemote()) return null;
            var branches = new List<string>();
            if (shell.Git("rev-parse", "--abbrev-ref", "HEAD") is { Ok: true } head && head.Text != "HEAD") branches.Add(head.Text);
            if (branch is not null && !branches.Contains(branch)) branches.Add(branch);
            var count = 0;
            foreach (var b in branches)
            {
                var result = shell.Run("gh", "pr", "list", "--head", b, "--state", "open", "--json", "number");
                if (!result.Ok) return null;
                count += JsonDocument.Parse(result.Text).RootElement.GetArrayLength();
            }
            return count;
        }
        catch (Exception e) when (e is JsonException or ShellException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
