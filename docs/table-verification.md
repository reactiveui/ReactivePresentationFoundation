# Table verification on 21 December 2026

At baseline eeae362f, the five existing TableCellInheritanceTests were compiled unchanged against genuine Microsoft.WindowsDesktop.App 11.0.0 on Windows x64, targeting net11.0-windows in Release with roll-forward disabled. All five passed without skips.

The assertions cover paragraph alignment inherited from a table cell, paragraph local alignment taking precedence, inherited flow direction, line height and stacking strategy, and default cell values. This corrects the inventory description which says that alignment and flow direction reach paragraphs through layout without property inheritance.

The existing FlowListItemProperties catalog cohort already covers list item properties. Its unchanged scope was not tested again.

A separate STA case arranged a WPF RichTextBox with three 100 DIP columns and zero spacing. A cell spanning two rows with 5 DIP padding and a 1 DIP border inset its text by 6 DIP. The second column started at x=105 on both rows. Its neighbor began at x=205. The final full-width row began at (5, 37.24). The four relative geometry assertions passed.

TabForward and TabBackward reported that they could execute but did not change selection in the disconnected editor, even after dispatcher idle. The navigation comparison needs a focused host. RPF navigation cases pass in the managed selection. Table pagination and list marker positioning remain separate questions.
