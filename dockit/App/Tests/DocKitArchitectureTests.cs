namespace DocKit.Tests;

using DocKit.Host;
using Umpire.Vsa.Testing.Unit;

public sealed class DocKitArchitectureTests : VsaArchitectureTest {
    [Test]
    public void The_app_class_binds_to_the_app_root() {
        Assert.That(At<DocKitApp>("App").Part, Is.EqualTo("App"));
    }
}
