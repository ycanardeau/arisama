namespace WebApp.CivilRegistration.Tests.People;

public class GenderTests
{
	[Theory]
	[InlineData(17, false)]
	[InlineData(18, true)]
	public void Male_CanMarryFromTheAgeOf18(int age, bool expected)
	{
		new Gender.Male().CanMarryAtAge(new Age(age)).Should().Be(expected);
	}

	[Theory]
	[InlineData(15, false)]
	[InlineData(16, true)]
	public void Female_CanMarryFromTheAgeOf16(int age, bool expected)
	{
		new Gender.Female().CanMarryAtAge(new Age(age)).Should().Be(expected);
	}

	[Fact]
	public void Male_CanBeOnlyHusband()
	{
		var gender = new Gender.Male();

		gender.CanBeHusband.Should().BeTrue();
		gender.CanBeWife.Should().BeFalse();
	}

	[Fact]
	public void Female_CanBeOnlyWife()
	{
		var gender = new Gender.Female();

		gender.CanBeHusband.Should().BeFalse();
		gender.CanBeWife.Should().BeTrue();
	}
}
