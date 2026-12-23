Three things for the block store:
1. The change log must survive a restart: keep it in the repository, not in memory.
2. Mirror each page to Notion after each change.
3. Bug: a query with an unknown column name returns no error. The column is only missing from the result.
