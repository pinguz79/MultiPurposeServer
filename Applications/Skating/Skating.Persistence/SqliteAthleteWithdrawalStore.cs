using Microsoft.Data.Sqlite;

using Skating.Core;

namespace Skating.Persistence
{
    internal sealed class SqliteAthleteWithdrawalStore(string databasePath)
    {
        private readonly SkatingDatabase _database = new(databasePath);

        internal AthleteWithdrawalPreview Preview(Guid id)
        {
            using var session = new PerformanceSession(_database, readOnly: true);
            return ReadPreview(session, id);
        }

        internal string Remove(AthleteWithdrawalPreview preview, IReadOnlyCollection<Guid> choreographyIds)
        {
            ArgumentNullException.ThrowIfNull(preview);
            ArgumentNullException.ThrowIfNull(choreographyIds);
            if (choreographyIds.Count == 0 || choreographyIds.Distinct().Count() != choreographyIds.Count)
            {
                throw new ArgumentException("Selezionare almeno una coreografia, senza duplicati.", nameof(choreographyIds));
            }
            using var session = new PerformanceSession(_database);
            var current = ReadPreview(session, preview.AthleteId);
            foreach (var id in choreographyIds)
            {
                var previous = preview.Impacts.SingleOrDefault(item => item.Participation.ChoreographyId == id);
                var impact = current.Impacts.SingleOrDefault(item => item.Participation.ChoreographyId == id);
                if (previous is null || impact is null || previous != impact || current.AthleteName != preview.AthleteName)
                {
                    throw new InvalidOperationException("Le partecipazioni sono cambiate. Riaprire l'anteprima prima di procedere.");
                }
                if (!impact.CanRemove)
                {
                    throw new InvalidOperationException($"{impact.Participation.Name}: {impact.BlockReason}");
                }
            }

            var backupPath = $"{Path.GetFullPath(databasePath)}.before-athlete-withdrawal-{preview.AthleteId:N}-{Guid.NewGuid():N}.bak";
            // Conserva una copia consistente prima delle scritture, mantenendo il lock sull'archivio operativo.
            using (var source = _database.Open(SqliteOpenMode.ReadOnly))
            using (var backup = new SkatingDatabase(backupPath).Open(SqliteOpenMode.ReadWriteCreate))
            {
                source.BackupDatabase(backup);
            }

            foreach (var id in choreographyIds)
            {
                var impact = current.Impacts.Single(item => item.Participation.ChoreographyId == id).Participation;
                var composition = impact.ResultComposition ?? throw new InvalidOperationException("Un assolo non può restare senza atleti.");
                session.Execute("DELETE FROM ChoreographyAthlete\nWHERE ChoreographyId = $id AND AthleteId = $athlete;", ("$id", id.ToString()), ("$athlete", preview.AthleteId.ToString()));
                session.Execute("UPDATE Choreography SET Composition = $composition\nWHERE Id = $id;", ("$composition", (int)composition), ("$id", id.ToString()));
                if (session.Scalar("""
                    SELECT COUNT(*)
                    FROM Choreography AS changed
                        JOIN Choreography AS other ON other.Id <> changed.Id AND other.Name = changed.Name COLLATE SKATING_NAME
                            AND other.DisciplineId = changed.DisciplineId AND other.CategoryId = changed.CategoryId AND other.LevelId = changed.LevelId
                    WHERE changed.Id = $id
                        AND NOT EXISTS (SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = changed.Id EXCEPT SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = other.Id)
                        AND NOT EXISTS (SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = other.Id EXCEPT SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = changed.Id);
                    """, ("$id", id.ToString())) != 0)
                {
                    throw new InvalidOperationException($"La rimozione produrrebbe una coreografia duplicata: «{impact.Name}». Nessuna modifica applicata.");
                }
            }
            // Numeri, blocchi, giurie e gara non cambiano: il ritiro non rigenera schede già distribuite.
            session.Commit();
            return backupPath;
        }

        private static AthleteWithdrawalPreview ReadPreview(PerformanceSession session, Guid id)
        {
            using var athleteCommand = session.Command("SELECT LastName || ' ' || FirstName\nFROM Athlete\nWHERE Id = $id;", ("$id", id.ToString()));
            var name = athleteCommand.ExecuteScalar() as string ?? throw new InvalidOperationException("L'atleta non esiste più. Aggiornare l'elenco.");
            using var command = session.Command("""
                SELECT choreography.Id, choreography.Name, school.Name, discipline.Name, category.Name, level.Name,
                    (SELECT COUNT(*) FROM ChoreographyAthlete WHERE ChoreographyId = choreography.Id), choreography.Composition,
                    (SELECT group_concat(AthleteId, ',') FROM (SELECT AthleteId FROM ChoreographyAthlete WHERE ChoreographyId = choreography.Id ORDER BY AthleteId)),
                    race.IsClosed, COALESCE(performance.IsConfirmed, 0), choreography.Status,
                    (SELECT COUNT(*) FROM Score WHERE ChoreographyId = choreography.Id)
                FROM Choreography AS choreography
                    JOIN School AS school ON school.Id = choreography.SchoolId
                    JOIN Discipline AS discipline ON discipline.Id = choreography.DisciplineId
                    JOIN Category AS category ON category.Id = choreography.CategoryId
                    JOIN Level AS level ON level.Id = choreography.LevelId
                    JOIN RaceConfiguration AS race ON race.DisciplineId = choreography.DisciplineId AND race.CategoryId = choreography.CategoryId AND race.LevelId = choreography.LevelId
                    LEFT JOIN Performance AS performance ON performance.ChoreographyId = choreography.Id
                WHERE EXISTS (SELECT 1 FROM ChoreographyAthlete WHERE ChoreographyId = choreography.Id AND AthleteId = $id)
                ORDER BY choreography.Id;
                """, ("$id", id.ToString()));
            using var reader = command.ExecuteReader();
            List<AthleteWithdrawalImpact> impacts = [];
            while (reader.Read())
            {
                var participation = new AthleteDeletionImpact(Guid.Parse(reader.GetString(0)), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5),
                    reader.GetInt32(6), (CompositionKind)reader.GetInt32(7), reader.GetString(8));
                string? reason = reader.GetInt32(12) > 0 ? "Sono già presenti voti, anche parziali."
                    : reader.GetBoolean(9) ? "La gara è chiusa."
                    : reader.GetBoolean(10) ? "L'esibizione è confermata."
                    : reader.GetInt32(11) != (int)PerformanceStatus.Active ? "Ripristinare prima lo stato attivo dell'esibizione."
                    : participation.Members == 1 ? "Assolo: usare Non presentata; non può restare senza atleti."
                    : null;
                impacts.Add(new AthleteWithdrawalImpact(participation, reason));
            }
            return new AthleteWithdrawalPreview(id, name, impacts);
        }
    }
}
