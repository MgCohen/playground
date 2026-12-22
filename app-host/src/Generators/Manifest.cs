using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AppHosting.Generators;

// The manifest apphost.json: the hosts in the artifact and the composition of the app.
sealed class Manifest {
    public IReadOnlyList<string>? Hosts { get; private set; }
    public IReadOnlyList<string> Services { get; private set; } = [];
    public IReadOnlyList<string> Descriptors { get; private set; } = [];
    public IReadOnlyList<string> Scan { get; private set; } = [];
    public IReadOnlyList<KeyValuePair<string, string>> Expose { get; private set; } = [];

    // Reads the manifest. A netstandard2.0 generator has no JSON library, so a small reader reads it.
    public static Manifest Read(string text) {
        if (new JsonReader(text).ReadDocument() is not Dictionary<string, object?> root) {
            throw new FormatException("The manifest must be a JSON object.");
        }
        return new Manifest {
            Hosts = root.TryGetValue("hosts", out var hosts) ? Strings(hosts, "hosts") : null,
            Services = root.TryGetValue("services", out var services) ? Strings(services, "services") : [],
            Descriptors = root.TryGetValue("descriptors", out var descriptors) ? Strings(descriptors, "descriptors") : [],
            Scan = root.TryGetValue("scan", out var scan) ? Strings(scan, "scan") : [],
            Expose = root.TryGetValue("expose", out var expose) ? Pairs(expose, "expose") : [],
        };
    }

    static List<string> Strings(object? value, string name) {
        var result = new List<string>();
        if (value is not List<object?> items) throw new FormatException($"\"{name}\" must be a list of strings.");
        foreach (var item in items) {
            result.Add(item as string ?? throw new FormatException($"\"{name}\" must be a list of strings."));
        }
        return result;
    }

    static List<KeyValuePair<string, string>> Pairs(object? value, string name) {
        var result = new List<KeyValuePair<string, string>>();
        if (value is not Dictionary<string, object?> members) throw new FormatException($"\"{name}\" must be an object of strings.");
        foreach (var member in members) {
            result.Add(new(member.Key, member.Value as string ?? throw new FormatException($"\"{name}\" must be an object of strings.")));
        }
        return result;
    }

    // Objects, lists, strings, numbers, true, false and null. Comments are not JSON and are an error.
    sealed class JsonReader(string text) {
        int at;

        public object? ReadDocument() {
            var value = ReadValue();
            Space();
            if (at < text.Length) throw Fail("text after the end");
            return value;
        }

        object? ReadValue() {
            Space();
            if (at >= text.Length) throw Fail("the end of the text");
            switch (text[at]) {
                case '{': return ReadObject();
                case '[': return ReadList();
                case '"': return ReadString();
                default: return ReadWord();
            }
        }

        Dictionary<string, object?> ReadObject() {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            at++;
            Space();
            if (Take('}')) return result;
            do {
                Space();
                if (at >= text.Length || text[at] != '"') throw Fail("a name");
                var name = ReadString();
                Space();
                if (!Take(':')) throw Fail("':'");
                result[name] = ReadValue();
                Space();
            } while (Take(','));
            if (!Take('}')) throw Fail("'}'");
            return result;
        }

        List<object?> ReadList() {
            var result = new List<object?>();
            at++;
            Space();
            if (Take(']')) return result;
            do {
                result.Add(ReadValue());
                Space();
            } while (Take(','));
            if (!Take(']')) throw Fail("']'");
            return result;
        }

        string ReadString() {
            var result = new StringBuilder();
            at++;
            while (at < text.Length && text[at] != '"') {
                var c = text[at++];
                if (c != '\\') {
                    result.Append(c);
                    continue;
                }
                if (at >= text.Length) break;
                var escape = text[at++];
                switch (escape) {
                    case 'n': result.Append('\n'); break;
                    case 't': result.Append('\t'); break;
                    case 'r': result.Append('\r'); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case 'u' when at + 4 <= text.Length:
                        result.Append((char)int.Parse(text.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        at += 4;
                        break;
                    default: result.Append(escape); break;
                }
            }
            if (!Take('"')) throw Fail("'\"'");
            return result.ToString();
        }

        object? ReadWord() {
            var start = at;
            while (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] is '-' or '+' or '.')) at++;
            var word = text.Substring(start, at - start);
            if (word.Length == 0) throw Fail("a value");
            return word == "null" ? null : word;
        }

        void Space() {
            while (at < text.Length && char.IsWhiteSpace(text[at])) at++;
        }

        bool Take(char c) {
            if (at < text.Length && text[at] == c) {
                at++;
                return true;
            }
            return false;
        }

        FormatException Fail(string expected) => new($"Expected {expected} at position {at}.");
    }
}
