namespace Lamina.Tests;

public sealed class BaggageTests
{
    [Theory]
    [InlineData("lamina.test=t-1,lamina.user=alice")]
    [InlineData("lamina.test = t-1 , lamina.user = alice")]
    public void BothSpellingsOfAMemberListParseToTheSameEntries(string header)
    {
        LaminaBaggage.Parse(header).ShouldBe(
            [new("lamina.test", "t-1"), new("lamina.user", "alice")],
            ignoreOrder: true);
    }

    [Fact]
    public void RepeatedHeadersAreJoinedIntoOneMemberList()
    {
        LaminaBaggage.Parse("lamina.test=t-1", "lamina.user = alice").ShouldBe(
            [new("lamina.test", "t-1"), new("lamina.user", "alice")],
            ignoreOrder: true);
    }

    [Fact]
    public void ValuesArePercentDecoded()
    {
        LaminaBaggage.Parse("note=a%20b%2Cc").ShouldBe([new("note", "a b,c")]);
    }

    [Theory]
    [InlineData("lamina.test=t-1")]
    [InlineData("other=x , lamina.test = t-1")]
    public void TheTestIdIsTheLaminaTestEntry(string header)
    {
        LaminaBaggage.TestId(header).ShouldBe("t-1");
    }

    [Theory]
    [InlineData("other=x")]
    [InlineData("")]
    [InlineData(null)]
    public void WithNoLaminaTestEntryThereIsNoTestId(string? header)
    {
        LaminaBaggage.TestId(header).ShouldBeNull();
    }

    [Fact]
    public void NoHeadersMeanNoEntries()
    {
        LaminaBaggage.Parse().ShouldBeEmpty();
    }

    [Fact]
    public void TheTestIdKeyIsLaminaTest()
    {
        LaminaBaggage.TestIdKey.ShouldBe("lamina.test");
    }
}
