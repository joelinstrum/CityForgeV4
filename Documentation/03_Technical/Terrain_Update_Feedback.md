# Terrain update feedback

Terrain update feedback

Successful Nature terrain commits mark their original district ID pending. NatureToolbar reflects the active union’s pending state on the Update Terrain button using the existing gold artwork; no scene search or terrain work runs in the UI refresh. Successful Update Terrain clears only the captured member IDs; failure/interruption retains pending state. Pending feedback is session state, not saved terrain metadata.

Update Terrain uses RegionLoadingOverlay.ShowOperation/BeginDistrict. It presents the overlay before native work, queues historical Nature edits in bounded batches, reports shoreline, river and finish phases, and refreshes the regraded river levels/depth too. The view/camera are disabled and districtLoading guards save/navigation during work. Duplicate operations and starting during bulk flatten are rejected. Completion restores prior enabled states. Nature modal stays behind the overlay so the completed controls return with the gold highlight cleared.

Progress is phase-based. The native shoreline refresh remains a synchronous main-thread step; its stage is presented before it runs. No fake timer percentages.

Native Unity checks passed on Providence County copy: committed Nature edit highlights gold; overlay/progress visible before work; progress monotonic; duplicate rejected; completion clears highlight, closes overlay and restores input; reopening controls retains completed state.
