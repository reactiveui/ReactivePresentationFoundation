public sealed class Contracts
{
    [Test]
    public void OfficialReferenceCompiledCallerExercisesActualActor()
    {
        if (string.IsNullOrEmpty(Media3DScalarSerializersReferenceCalls.Run())) throw new Exception("Missing caller result");
    }
}
