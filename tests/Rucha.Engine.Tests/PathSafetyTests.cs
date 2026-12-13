using Rucha.Core;

namespace Rucha.Engine.Tests;

public class PathSafetyTests
{
    [Theory]
    [InlineData("ok/file.txt", true)]
    [InlineData("a/../b.txt", true)]
    [InlineData("../evil.txt", false)]
    [InlineData("a/../../x", false)]
    [InlineData("/abs", false)]
    [InlineData(@"C:\abs", false)]
    public void IsSafeArchivePath_cases(string path, bool expected)
    {
        Assert.Equal(expected, PathSafety.IsSafeArchivePath(path));
    }
}
