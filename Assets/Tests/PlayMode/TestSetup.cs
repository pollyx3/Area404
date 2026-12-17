using NUnit.Framework;

namespace Area404.Tests
{
    /// <summary>Before any play mode test: rooms play on their own (no facility around them) unless a test says so,
    /// with the classic keys.</summary>
    [SetUpFixture]
    public class TestSetup
    {
        [OneTimeSetUp]
        public void BeforeAll()
        {
            FacilityDirector.Enabled = false;
            ControlScheme.UseForNow(Controls.Classic); // the tests name the classic keys (the saved choice stays)
        }

        [OneTimeTearDown]
        public void AfterAll() => FacilityDirector.Enabled = true;
    }
}
