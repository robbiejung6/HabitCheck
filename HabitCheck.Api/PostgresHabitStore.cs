using Microsoft.EntityFrameworkCore;

namespace HabitCheck.Api;

public sealed class PostgresHabitStore(DbContextOptions<PostgresHabitStore> options)
    : DbContext(options), IHabitStore
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Habit>().ToTable("habits");
        model.Entity<Habit>().Property(habit => habit.Owner).IsRequired();
        model.Entity<DailyCheckIn>().ToTable("check_ins").HasKey(x => new { x.HabitId, x.Date });
        model.Entity<DailyCheckIn>().HasOne<Habit>().WithMany().HasForeignKey(x => x.HabitId);
    }

    public Habit[] List(string owner) => Set<Habit>().AsNoTracking()
        .Where(x => x.Owner == owner).OrderBy(x => x.Id).ToArray();

    public Habit? Find(string owner, int id) => Set<Habit>().AsNoTracking()
        .SingleOrDefault(x => x.Id == id && x.Owner == owner);

    Habit IHabitStore.Add(string owner, string name)
    {
        var habit = new Habit(0, name) { Owner = owner };
        Set<Habit>().Add(habit);
        SaveChanges();
        return habit;
    }

    public bool TryAddCheckIn(Habit habit, DateOnly date) =>
        Database.ExecuteSqlInterpolated(
            $"""INSERT INTO check_ins ("HabitId", "Date") VALUES ({habit.Id}, {date}) ON CONFLICT ("HabitId", "Date") DO NOTHING""") == 1;

    public DateOnly[] ListCheckInDates(Habit habit) => Set<DailyCheckIn>()
        .Where(x => x.HabitId == habit.Id).OrderBy(x => x.Date).Select(x => x.Date).ToArray();

    private sealed record DailyCheckIn(int HabitId, DateOnly Date);
}
