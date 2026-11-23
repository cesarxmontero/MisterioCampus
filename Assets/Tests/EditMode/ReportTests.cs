using Misterio.Core;
using NUnit.Framework;

namespace Misterio.Tests
{
    public class ReportTests
    {
        // El informe copiado de la solución
        static Report CorrectReport(CaseDefinition c, Solution solution)
        {
            Report report = new Report(c.Suspects.Count);
            for (int s = 0; s < c.Suspects.Count; s++)
            {
                report.PlaceOf[s] = solution.PlaceOf[s];
                report.ActivityOf[s] = solution.ActivityOf[s];
            }
            return report;
        }

        [Test]
        public void NewReport_SaysWhatIsMissing()
        {
            Assert.AreEqual("Falta dónde estaba Josep.", new Report(4).Problem(ExampleCases.Basic()));
        }

        [Test]
        public void CorrectReport_NoProblemAndNoMistakes()
        {
            CaseDefinition c = ExampleCases.Basic();
            Solution solution = CompleteSolver.FindSolutions(c, 2)[0];
            Report report = CorrectReport(c, solution);

            Assert.IsNull(report.Problem(c));
            Assert.AreEqual(0, report.Mistakes(solution));
            Assert.AreEqual(solution.WhoWasIn(c.CrimePlace), report.Culprit(c));
        }

        [Test]
        public void TwoInTheSamePlace_CannotBePresented()
        {
            CaseDefinition c = ExampleCases.Basic();
            Report report = CorrectReport(c, CompleteSolver.FindSolutions(c, 2)[0]);
            report.PlaceOf[1] = report.PlaceOf[0];

            Assert.AreEqual("Josep y Ari no pueden estar los dos en " + c.Places[report.PlaceOf[0]] + ".", report.Problem(c));
        }

        [Test]
        public void NobodyInTheLibrary_CannotBePresented()
        {
            // 3 sospechosos y 4 lugares, así que un lugar queda vacío pero no puede ser el del robo
            CaseDefinition c = ExampleCases.Empty(3, 4, 3);
            Report report = new Report(3);
            for (int s = 0; s < 3; s++)
            {
                report.PlaceOf[s] = s + 1;
                report.ActivityOf[s] = s;
            }

            Assert.AreEqual("Alguien tenía que estar en " + c.Places[c.CrimePlace] + ".", report.Problem(c));
        }

        [Test]
        public void SwappedActivities_TwoMistakes()
        {
            CaseDefinition c = ExampleCases.Basic();
            Solution solution = CompleteSolver.FindSolutions(c, 2)[0];
            Report report = CorrectReport(c, solution);
            report.ActivityOf[0] = solution.ActivityOf[1];
            report.ActivityOf[1] = solution.ActivityOf[0];

            Assert.IsNull(report.Problem(c)); // se puede presentar aunque esté mal
            Assert.AreEqual(2, report.Mistakes(solution));
        }
    }
}