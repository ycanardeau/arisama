using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.Tests;

internal static class TestDb
{
	public static string NewName() => Guid.NewGuid().ToString();

	public static ApplicationDbContext Create(string name) =>
		new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(name).Options);
}
