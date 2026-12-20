# App: Notes (tests/Fixtures/Notes in vsa-template)

A sample VSA app. One feature module, Notebook. Each slice has a request or event, a handler and its messages.

## Capability catalog

| ID | Kind | Content |
|---|---|---|
| notebook | capability | Notes of an author: Note (Id, Author, Title), NoteRepository, NoteStore, NotebookPresenter |
| create-note | command slice | CreateNoteRequest(AuthorId, Title) -> NoteCreated; title required, max length |
| delete-note | command slice | DeleteNoteRequest(Id) -> NoteDeleted; not found error |
| list-notes | view slice | Lists the notes of an author from the repository |
| log-note-created | automation slice | Reacts to NoteCreated and writes a log line |
| ping | capability | Health check |

No other capability exists in the app. Other systems (email, scheduler, files, search) are in the system catalog below.
