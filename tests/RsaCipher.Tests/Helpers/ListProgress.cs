namespace RsaCipher.Tests.Helpers;

/// <summary>Zbiera hlásenia hneď. Progress&lt;T&gt; ich posiela asynchrónne, preto sa v testoch nehodí.</summary>
public sealed class ListProgress : IProgress<string>
{
    public List<string> Messages { get; } = new();

    public void Report(string value) => Messages.Add(value);
}
