namespace AwA.Arc;

/// <summary>
/// Distinguishes an omitted input prop from an explicitly supplied null.
/// Generated AdoptProps copies even omitted properties onto the mounted instance.
/// Only a fresh component knows which setters the caller used. CanAdoptProps
/// checks that the binding mode matches before these copies take place.
/// </summary>
internal struct InputValue<T>
{
    public T Value { get; private set; }
    public bool IsSpecified { get; private set; }

    public void Assign(T value, bool mounted)
    {
        Value = value;
        if (!mounted || value is not null) IsSpecified = true;
    }
}
