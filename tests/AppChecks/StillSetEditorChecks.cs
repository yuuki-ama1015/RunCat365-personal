using System.Reflection;
using RunCat365;

namespace AppChecks
{
    internal static class StillSetEditorChecks
    {
        internal static void Run()
        {
            var repository = new StillSetRepository();
            const string missingSetName = "AppChecks Missing Set";
            Check.That(!repository.Exists(missingSetName), "check set name is unused");

            using var editing = new StillSetForm(repository, missingSetName);
            Check.That(editing.IsEditing(missingSetName.ToUpperInvariant()), "editor matches its set ignoring case");
            Check.That(!editing.IsEditing("Another Set"), "editor does not match another set");
            Check.That(!editing.IsEditing(null), "editor for a set does not match a new set");
            Check.That(!editing.HasUnsavedChanges, "editor starts without unsaved changes");

            using var creating = new StillSetForm(repository);
            Check.That(creating.IsEditing(null), "new set editor matches a new set");
            Check.That(creating.IsEditing(" "), "new set editor matches a blank name");
            Check.That(!creating.IsEditing(missingSetName), "new set editor does not match a named set");

            var nameTextBox = (TextBox)typeof(StillSetForm)
                .GetField("nameTextBox", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(creating)!;
            nameTextBox.Text = "Typed";
            Check.That(creating.HasUnsavedChanges, "typing a name marks unsaved changes");
            Check.Pass("still set editor", 8);
        }
    }
}
