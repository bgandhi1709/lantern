using Lantern.Core.Constants;
using Lantern.Core.Models;

namespace Lantern.Api.Tests.Models;

public sealed class ChapterStateTests
{
    [Theory]
    [InlineData(0, ChapterState.Planned)]
    [InlineData(1, ChapterState.Checked)]
    [InlineData(3, ChapterState.Checked)]
    public void AnAttempt_IsCheckedOnceItHasACheck(int checks, ChapterState expected) =>
        Assert.Equal(expected, new Attempt { Checks = [.. Enumerable.Range(1, checks).Select(number => new Check { CheckNumber = number })] }.State);

    [Fact]
    public void AChapter_IsNotStartedWithoutAttempts_PlannedWhileItsLatestIsUnchecked_AndCheckedOnceItIs()
    {
        var open = new AttemptProgress { CheckedAt = null };
        var checkedOne = new AttemptProgress { CheckedAt = DateTimeOffset.UnixEpoch };

        Assert.Equal(
            (ChapterState.NotStarted, ChapterState.Planned, ChapterState.Checked, ChapterState.Planned),
            (
                new ChapterProgress([], 3).State,
                new ChapterProgress([open], 3).State,
                new ChapterProgress([checkedOne], 3).State,
                new ChapterProgress([checkedOne, open], 3).State
            )
        );
    }
}
