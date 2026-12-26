package com.chrispulman.rpf.designer.xaml

import com.chrispulman.rpf.designer.host.Json
import com.chrispulman.rpf.designer.Observations

class XamlScannerTest(private val results: Observations) {
    private val sample = """<UserControl x:Class="A.B" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
  <!-- a <Fake/> comment -->
  <Grid Margin="4,5">
    <Button Content="a > b" />
    <StackPanel>
      <TextBlock Text="hi"></TextBlock>
    </StackPanel>
  </Grid>
</UserControl>"""

    fun buildsTreeWithOffsets() {
        val root = XamlScanner.scan(sample)!!
        results.compare("UserControl", root.name)
        results.compare(sample.length, root.end)
        val grid = root.children.single()
        results.compare("Grid", grid.name)
        results.compare(listOf("Button", "StackPanel"), grid.children.map { it.name })
        val button = grid.children[0]
        results.truth(button.selfClosing)
        results.compare("a > b", button.attr("Content")!!.value)
        results.compare("<Button Content=\"a > b\" />", sample.substring(button.start, button.end))
        results.compare(listOf(0, 0), button.path())
    }

    fun resolvesPathsAndFindsInnermost() {
        val root = XamlScanner.scan(sample)!!
        val tb = XamlScanner.findAt(root, sample.indexOf("<TextBlock") + 3)!!
        results.compare("TextBlock", tb.name)
        results.truth(tb == XamlScanner.resolve(root, tb.path()))
        results.isNull(XamlScanner.findAt(root, sample.length + 5))
    }

    fun mapsHostPositionsToOffsets() {
        val offset = XamlScanner.lineColumnToOffset(sample, 4, 6) - 1
        results.compare('<', sample[offset])
        results.truth(sample.startsWith("<Button", offset))
    }

    fun toleratesIncompleteDocuments() {
        val root = XamlScanner.scan("<Grid><Button Content=\"x\"")
        results.notNull(root)
        results.compare("Grid", root!!.name)
    }

    fun propertyElementsAreFlagged() {
        val root = XamlScanner.scan("<Window><Window.Resources><Foo/></Window.Resources><Grid/></Window>")!!
        results.truth(root.children[0].isPropertyElement)
        results.compare(listOf("Grid"), root.objectChildren.map { it.name })
    }

    fun jsonRoundTrips() {
        val text = Json.write(mapOf("a" to "x\"y\n", "b" to listOf(1, 2.5, null, true)))
        val parsed = Json.parse(text) as Map<*, *>
        results.compare("x\"y\n", parsed["a"])
        results.compare(listOf(1.0, 2.5, null, true), parsed["b"])
    }
}
