''' <summary>One measured settings page switch, from the activation to the first idle after its paint.</summary>
Friend Structure PageSwitchSample
    Friend ReadOnly PageId As String
    Friend ReadOnly Milliseconds As Double
    ''' <summary>True for the first visit of the page in this window, false for a warm switch.</summary>
    Friend ReadOnly FirstVisit As Boolean

    Friend Sub New(pageId As String, milliseconds As Double, firstVisit As Boolean)
        Me.PageId = pageId
        Me.Milliseconds = milliseconds
        Me.FirstVisit = firstVisit
    End Sub
End Structure

''' <summary>
''' Page-switch timings kept in memory for the diagnostic report, because Release builds drop Debug output and the
''' budgets (warm p95 under 150 ms, first visit p95 under 500 ms) need raw samples, not a log. A bounded ring: the
''' oldest sample goes when the buffer is full, so a long session never grows it. UI thread only.
''' </summary>
Friend Module UiTiming

    Private Const Capacity As Integer = 200

    Private ReadOnly Samples As New Queue(Of PageSwitchSample)
    Private _pending As Stopwatch
    Private _pendingPage As String
    Private _pendingFirst As Boolean

    ''' <summary>
    ''' Starts timing a switch to a page. The sample is taken at the next application idle, which comes after the
    ''' page's paint messages were handled. A newer switch before that idle replaces the older one, so a stale
    ''' measurement never lands on the page now shown.
    ''' </summary>
    Friend Sub BeginSwitch(pageId As String, firstVisit As Boolean)
        If _pending Is Nothing Then AddHandler System.Windows.Forms.Application.Idle, AddressOf OnIdle
        _pending = Stopwatch.StartNew()
        _pendingPage = pageId
        _pendingFirst = firstVisit
    End Sub

    Friend Function Snapshot() As List(Of PageSwitchSample)
        Return Samples.ToList()
    End Function

    Private Sub OnIdle(sender As Object, e As EventArgs)
        RemoveHandler System.Windows.Forms.Application.Idle, AddressOf OnIdle
        If _pending Is Nothing Then Return
        _pending.Stop()
        If Samples.Count >= Capacity Then Samples.Dequeue()
        Samples.Enqueue(New PageSwitchSample(_pendingPage, _pending.Elapsed.TotalMilliseconds, _pendingFirst))
        _pending = Nothing
    End Sub

End Module
