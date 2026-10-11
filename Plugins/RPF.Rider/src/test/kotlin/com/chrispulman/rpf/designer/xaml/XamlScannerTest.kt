package com.chrispulman.rpf.designer.xaml

import com.chrispulman.rpf.designer.host.Json
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class XamlScannerTest {
    private val sample = """<UserControl x:Class="A.B" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
  <!-- a <Fake/> comment -->
  <Grid Margin="4,5">
    <Button Content="a > b" />
    <StackPanel>
      <TextBlock Text="hi"></TextBlock>
    </StackPanel>
  </Grid>
</UserControl>"""

    @Test
    fun buildsTreeWithOffsets() {
        val root = XamlScanner.scan(sample)!!
        assertEquals("UserControl", root.name)
        assertEquals(sample.length, root.end)
        val grid = root.children.single()
        assertEquals("Grid", grid.name)
        assertEquals(listOf("Button", "StackPanel"), grid.children.map { it.name })
        val button = grid.children[0]
        assertTrue(button.selfClosing)
        assertEquals("a > b", button.attr("Content")!!.value)
        assertEquals("<Button Content=\"a > b\" />", sample.substring(button.start, button.end))
        assertEquals(listOf(0, 0), button.path())
    }

    @Test
    fun resolvesPathsAndFindsInnermost() {
        val root = XamlScanner.scan(sample)!!
        val tb = XamlScanner.findAt(root, sample.indexOf("<TextBlock") + 3)!!
        assertEquals("TextBlock", tb.name)
        assertEquals(tb, XamlScanner.resolve(root, tb.path()))
        assertNull(XamlScanner.findAt(root, sample.length + 5))
    }

    @Test
    fun mapsHostPositionsToOffsets() {
        val offset = XamlScanner.lineColumnToOffset(sample, 4, 6) - 1
        assertEquals('<', sample[offset])
        assertTrue(sample.startsWith("<Button", offset))
    }

    @Test
    fun toleratesIncompleteDocuments() {
        val root = XamlScanner.scan("<Grid><Button Content=\"x\"")
        assertNotNull(root)
        assertEquals("Grid", root!!.name)
    }

    @Test
    fun propertyElementsAreFlagged() {
        val root = XamlScanner.scan("<Window><Window.Resources><Foo/></Window.Resources><Grid/></Window>")!!
        assertTrue(root.children[0].isPropertyElement)
        assertEquals(listOf("Grid"), root.objectChildren.map { it.name })
    }

    @Test
    fun jsonRoundTrips() {
        val text = Json.write(mapOf("a" to "x\"y\n", "b" to listOf(1, 2.5, null, true)))
        val parsed = Json.parse(text) as Map<*, *>
        assertEquals("x\"y\n", parsed["a"])
        assertEquals(listOf(1.0, 2.5, null, true), parsed["b"])
    }
}
