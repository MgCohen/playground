Brainstorm, export spike.

We want DocKit documents to leave the store as files that other tools read.
Three targets: Notion pages, slide decks, and plain Markdown for git.
The export reads the document data and the block renders. It never reads a file of another tool.
Each target is one format folder with a page render. A block can add its own render for a format.
Risk: Notion has a limit of 100 blocks for each request. The lead of the project is Ana.
Effort: about 3 days.
