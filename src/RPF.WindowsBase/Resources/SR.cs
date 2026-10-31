// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace MS.Internal.WindowsBase;

/// <summary>Provides the WindowsBase resource strings, read from the embedded <c>Resources/SR.resx</c> resource.</summary>
internal static class SR
{
    /// <summary>Reads the strings from the manifest resource generated from <c>Resources/SR.resx</c>, which is named after this type.</summary>
    private static readonly ResourceManager _resourceManager = new(typeof(SR));

    /// <summary>Gets the <c>WPF_UILanguage</c> resource string.</summary>
    internal static string WPF_UILanguage => Required(nameof(WPF_UILanguage));

    /// <summary>Gets the <c>Rect_CannotModifyEmptyRect</c> resource string.</summary>
    internal static string Rect_CannotModifyEmptyRect => Required(nameof(Rect_CannotModifyEmptyRect));

    /// <summary>Gets the <c>Rect_CannotCallMethod</c> resource string.</summary>
    internal static string Rect_CannotCallMethod => Required(nameof(Rect_CannotCallMethod));

    /// <summary>Gets the <c>Size_WidthAndHeightCannotBeNegative</c> resource string.</summary>
    internal static string Size_WidthAndHeightCannotBeNegative => Required(nameof(Size_WidthAndHeightCannotBeNegative));

    /// <summary>Gets the <c>Size_WidthCannotBeNegative</c> resource string.</summary>
    internal static string Size_WidthCannotBeNegative => Required(nameof(Size_WidthCannotBeNegative));

    /// <summary>Gets the <c>Size_HeightCannotBeNegative</c> resource string.</summary>
    internal static string Size_HeightCannotBeNegative => Required(nameof(Size_HeightCannotBeNegative));

    /// <summary>Gets the <c>Size_CannotModifyEmptySize</c> resource string.</summary>
    internal static string Size_CannotModifyEmptySize => Required(nameof(Size_CannotModifyEmptySize));

    /// <summary>Gets the <c>Transform_NotInvertible</c> resource string.</summary>
    internal static string Transform_NotInvertible => Required(nameof(Transform_NotInvertible));

    /// <summary>Gets the <c>ReferenceIsNull</c> resource string.</summary>
    internal static string ReferenceIsNull => Required(nameof(ReferenceIsNull));

    /// <summary>Gets the <c>Freezable_UnregisteredHandler</c> resource string.</summary>
    internal static string Freezable_UnregisteredHandler => Required(nameof(Freezable_UnregisteredHandler));

    /// <summary>Gets the <c>Freezable_AttemptToUseInnerValueWithDifferentThread</c> resource string.</summary>
    internal static string Freezable_AttemptToUseInnerValueWithDifferentThread => Required(nameof(Freezable_AttemptToUseInnerValueWithDifferentThread));

    /// <summary>Gets the <c>Freezable_CantFreeze</c> resource string.</summary>
    internal static string Freezable_CantFreeze => Required(nameof(Freezable_CantFreeze));

    /// <summary>Gets the <c>Freezable_NotAContext</c> resource string.</summary>
    internal static string Freezable_NotAContext => Required(nameof(Freezable_NotAContext));

    /// <summary>Gets the <c>InvalidPriority</c> resource string.</summary>
    internal static string InvalidPriority => Required(nameof(InvalidPriority));

    /// <summary>Gets the <c>InvalidPriorityRangeOrder</c> resource string.</summary>
    internal static string InvalidPriorityRangeOrder => Required(nameof(InvalidPriorityRangeOrder));

    /// <summary>Gets the <c>DispatcherHasShutdown</c> resource string.</summary>
    internal static string DispatcherHasShutdown => Required(nameof(DispatcherHasShutdown));

    /// <summary>Gets the <c>ThreadMayNotWaitOnOperationsAlreadyExecutingOnTheSameThread</c> resource string.</summary>
    internal static string ThreadMayNotWaitOnOperationsAlreadyExecutingOnTheSameThread => Required(nameof(ThreadMayNotWaitOnOperationsAlreadyExecutingOnTheSameThread));

    /// <summary>Gets the <c>VerifyAccess</c> resource string.</summary>
    internal static string VerifyAccess => Required(nameof(VerifyAccess));

    /// <summary>Gets the <c>MismatchedDispatchers</c> resource string.</summary>
    internal static string MismatchedDispatchers => Required(nameof(MismatchedDispatchers));

    /// <summary>Gets the <c>DispatcherProcessingDisabledButStillPumping</c> resource string.</summary>
    internal static string DispatcherProcessingDisabledButStillPumping => Required(nameof(DispatcherProcessingDisabledButStillPumping));

    /// <summary>Gets the <c>DispatcherProcessingDisabled</c> resource string.</summary>
    internal static string DispatcherProcessingDisabled => Required(nameof(DispatcherProcessingDisabled));

    /// <summary>Gets the <c>DispatcherPriorityAwaiterInvalid</c> resource string.</summary>
    internal static string DispatcherPriorityAwaiterInvalid => Required(nameof(DispatcherPriorityAwaiterInvalid));

    /// <summary>Gets the <c>DispatcherYieldNoAvailableDispatcher</c> resource string.</summary>
    internal static string DispatcherYieldNoAvailableDispatcher => Required(nameof(DispatcherYieldNoAvailableDispatcher));

    /// <summary>Gets the <c>DispatcherRequestProcessingFailed</c> resource string.</summary>
    internal static string DispatcherRequestProcessingFailed => Required(nameof(DispatcherRequestProcessingFailed));

    /// <summary>Gets the <c>Unsupported_Modifier</c> resource string.</summary>
    internal static string Unsupported_Modifier => Required(nameof(Unsupported_Modifier));

    /// <summary>Gets the <c>TimeSpanPeriodOutOfRange_TooSmall</c> resource string.</summary>
    internal static string TimeSpanPeriodOutOfRange_TooSmall => Required(nameof(TimeSpanPeriodOutOfRange_TooSmall));

    /// <summary>Gets the <c>TimeSpanPeriodOutOfRange_TooLarge</c> resource string.</summary>
    internal static string TimeSpanPeriodOutOfRange_TooLarge => Required(nameof(TimeSpanPeriodOutOfRange_TooLarge));

    /// <summary>Gets the <c>ClearOnReadOnlyObjectNotAllowed</c> resource string.</summary>
    internal static string ClearOnReadOnlyObjectNotAllowed => Required(nameof(ClearOnReadOnlyObjectNotAllowed));

    /// <summary>Gets the <c>DefaultValueAutoAssignFailed</c> resource string.</summary>
    internal static string DefaultValueAutoAssignFailed => Required(nameof(DefaultValueAutoAssignFailed));

    /// <summary>Gets the <c>DefaultValueMayNotBeExpression</c> resource string.</summary>
    internal static string DefaultValueMayNotBeExpression => Required(nameof(DefaultValueMayNotBeExpression));

    /// <summary>Gets the <c>DefaultValueMayNotBeUnset</c> resource string.</summary>
    internal static string DefaultValueMayNotBeUnset => Required(nameof(DefaultValueMayNotBeUnset));

    /// <summary>Gets the <c>DefaultValueMustBeFreeThreaded</c> resource string.</summary>
    internal static string DefaultValueMustBeFreeThreaded => Required(nameof(DefaultValueMustBeFreeThreaded));

    /// <summary>Gets the <c>DefaultValuePropertyTypeMismatch</c> resource string.</summary>
    internal static string DefaultValuePropertyTypeMismatch => Required(nameof(DefaultValuePropertyTypeMismatch));

    /// <summary>Gets the <c>DefaultValueInvalid</c> resource string.</summary>
    internal static string DefaultValueInvalid => Required(nameof(DefaultValueInvalid));

    /// <summary>Gets the <c>DTypeNotSupportForSystemType</c> resource string.</summary>
    internal static string DTypeNotSupportForSystemType => Required(nameof(DTypeNotSupportForSystemType));

    /// <summary>Gets the <c>InvalidPropertyValue</c> resource string.</summary>
    internal static string InvalidPropertyValue => Required(nameof(InvalidPropertyValue));

    /// <summary>Gets the <c>LocalValueEnumerationOutOfBounds</c> resource string.</summary>
    internal static string LocalValueEnumerationOutOfBounds => Required(nameof(LocalValueEnumerationOutOfBounds));

    /// <summary>Gets the <c>LocalValueEnumerationReset</c> resource string.</summary>
    internal static string LocalValueEnumerationReset => Required(nameof(LocalValueEnumerationReset));

    /// <summary>Gets the <c>LocalValueEnumerationInvalidated</c> resource string.</summary>
    internal static string LocalValueEnumerationInvalidated => Required(nameof(LocalValueEnumerationInvalidated));

    /// <summary>Gets the <c>OverridingMetadataDoesNotMatchBaseMetadataType</c> resource string.</summary>
    internal static string OverridingMetadataDoesNotMatchBaseMetadataType => Required(nameof(OverridingMetadataDoesNotMatchBaseMetadataType));

    /// <summary>Gets the <c>PropertyAlreadyRegistered</c> resource string.</summary>
    internal static string PropertyAlreadyRegistered => Required(nameof(PropertyAlreadyRegistered));

    /// <summary>Gets the <c>PropertyNotReadOnly</c> resource string.</summary>
    internal static string PropertyNotReadOnly => Required(nameof(PropertyNotReadOnly));

    /// <summary>Gets the <c>ReadOnlyChangeNotAllowed</c> resource string.</summary>
    internal static string ReadOnlyChangeNotAllowed => Required(nameof(ReadOnlyChangeNotAllowed));

    /// <summary>Gets the <c>ReadOnlyKeyNotAuthorized</c> resource string.</summary>
    internal static string ReadOnlyKeyNotAuthorized => Required(nameof(ReadOnlyKeyNotAuthorized));

    /// <summary>Gets the <c>ReadOnlyOverrideNotAllowed</c> resource string.</summary>
    internal static string ReadOnlyOverrideNotAllowed => Required(nameof(ReadOnlyOverrideNotAllowed));

    /// <summary>Gets the <c>ReadOnlyOverrideKeyNotAuthorized</c> resource string.</summary>
    internal static string ReadOnlyOverrideKeyNotAuthorized => Required(nameof(ReadOnlyOverrideKeyNotAuthorized));

    /// <summary>Gets the <c>ReadOnlyDesignerCoersionNotAllowed</c> resource string.</summary>
    internal static string ReadOnlyDesignerCoersionNotAllowed => Required(nameof(ReadOnlyDesignerCoersionNotAllowed));

    /// <summary>Gets the <c>SetOnReadOnlyObjectNotAllowed</c> resource string.</summary>
    internal static string SetOnReadOnlyObjectNotAllowed => Required(nameof(SetOnReadOnlyObjectNotAllowed));

    /// <summary>Gets the <c>ShareableExpressionsCannotChangeSources</c> resource string.</summary>
    internal static string ShareableExpressionsCannotChangeSources => Required(nameof(ShareableExpressionsCannotChangeSources));

    /// <summary>Gets the <c>SharingNonSharableExpression</c> resource string.</summary>
    internal static string SharingNonSharableExpression => Required(nameof(SharingNonSharableExpression));

    /// <summary>Gets the <c>SpecialMethodMustBePublic</c> resource string.</summary>
    internal static string SpecialMethodMustBePublic => Required(nameof(SpecialMethodMustBePublic));

    /// <summary>Gets the <c>SourcesMustBeInSameThread</c> resource string.</summary>
    internal static string SourcesMustBeInSameThread => Required(nameof(SourcesMustBeInSameThread));

    /// <summary>Gets the <c>SourceChangeExpressionMismatch</c> resource string.</summary>
    internal static string SourceChangeExpressionMismatch => Required(nameof(SourceChangeExpressionMismatch));

    /// <summary>Gets the <c>TooManyDependencyProperties</c> resource string.</summary>
    internal static string TooManyDependencyProperties => Required(nameof(TooManyDependencyProperties));

    /// <summary>Gets the <c>TypeMetadataAlreadyInUse</c> resource string.</summary>
    internal static string TypeMetadataAlreadyInUse => Required(nameof(TypeMetadataAlreadyInUse));

    /// <summary>Gets the <c>TypeMetadataAlreadyRegistered</c> resource string.</summary>
    internal static string TypeMetadataAlreadyRegistered => Required(nameof(TypeMetadataAlreadyRegistered));

    /// <summary>Gets the <c>TypeMustBeDependencyObjectDerived</c> resource string.</summary>
    internal static string TypeMustBeDependencyObjectDerived => Required(nameof(TypeMustBeDependencyObjectDerived));

    /// <summary>Gets the <c>UnknownExpressionMode</c> resource string.</summary>
    internal static string UnknownExpressionMode => Required(nameof(UnknownExpressionMode));

    /// <summary>Gets the <c>CompoundFilePathNullEmpty</c> resource string.</summary>
    internal static string CompoundFilePathNullEmpty => Required(nameof(CompoundFilePathNullEmpty));

    /// <summary>Gets the <c>CanNotCreateContainerOnReadOnlyStream</c> resource string.</summary>
    internal static string CanNotCreateContainerOnReadOnlyStream => Required(nameof(CanNotCreateContainerOnReadOnlyStream));

    /// <summary>Gets the <c>CanNotCreateAsReadOnly</c> resource string.</summary>
    internal static string CanNotCreateAsReadOnly => Required(nameof(CanNotCreateAsReadOnly));

    /// <summary>Gets the <c>CanNotCreateInReadOnly</c> resource string.</summary>
    internal static string CanNotCreateInReadOnly => Required(nameof(CanNotCreateInReadOnly));

    /// <summary>Gets the <c>CanNotCreateStorageRootOnNonReadableStream</c> resource string.</summary>
    internal static string CanNotCreateStorageRootOnNonReadableStream => Required(nameof(CanNotCreateStorageRootOnNonReadableStream));

    /// <summary>Gets the <c>CanNotDelete</c> resource string.</summary>
    internal static string CanNotDelete => Required(nameof(CanNotDelete));

    /// <summary>Gets the <c>CanNotDeleteAccessDenied</c> resource string.</summary>
    internal static string CanNotDeleteAccessDenied => Required(nameof(CanNotDeleteAccessDenied));

    /// <summary>Gets the <c>CanNotCreateAccessDenied</c> resource string.</summary>
    internal static string CanNotCreateAccessDenied => Required(nameof(CanNotCreateAccessDenied));

    /// <summary>Gets the <c>CanNotDeleteInReadOnly</c> resource string.</summary>
    internal static string CanNotDeleteInReadOnly => Required(nameof(CanNotDeleteInReadOnly));

    /// <summary>Gets the <c>CanNotDeleteNonEmptyStorage</c> resource string.</summary>
    internal static string CanNotDeleteNonEmptyStorage => Required(nameof(CanNotDeleteNonEmptyStorage));

    /// <summary>Gets the <c>CanNotDeleteRoot</c> resource string.</summary>
    internal static string CanNotDeleteRoot => Required(nameof(CanNotDeleteRoot));

    /// <summary>Gets the <c>CanNotOnNonExistStorage</c> resource string.</summary>
    internal static string CanNotOnNonExistStorage => Required(nameof(CanNotOnNonExistStorage));

    /// <summary>Gets the <c>CanNotOpenStorage</c> resource string.</summary>
    internal static string CanNotOpenStorage => Required(nameof(CanNotOpenStorage));

    /// <summary>Gets the <c>ContainerNotFound</c> resource string.</summary>
    internal static string ContainerNotFound => Required(nameof(ContainerNotFound));

    /// <summary>Gets the <c>ContainerCanNotOpen</c> resource string.</summary>
    internal static string ContainerCanNotOpen => Required(nameof(ContainerCanNotOpen));

    /// <summary>Gets the <c>CreateModeMustBeCreateOrOpen</c> resource string.</summary>
    internal static string CreateModeMustBeCreateOrOpen => Required(nameof(CreateModeMustBeCreateOrOpen));

    /// <summary>Gets the <c>CFAPIFailure</c> resource string.</summary>
    internal static string CFAPIFailure => Required(nameof(CFAPIFailure));

    /// <summary>Gets the <c>DataSpaceLabelInUse</c> resource string.</summary>
    internal static string DataSpaceLabelInUse => Required(nameof(DataSpaceLabelInUse));

    /// <summary>Gets the <c>DataSpaceLabelInvalidEmpty</c> resource string.</summary>
    internal static string DataSpaceLabelInvalidEmpty => Required(nameof(DataSpaceLabelInvalidEmpty));

    /// <summary>Gets the <c>DataSpaceLabelUndefined</c> resource string.</summary>
    internal static string DataSpaceLabelUndefined => Required(nameof(DataSpaceLabelUndefined));

    /// <summary>Gets the <c>DataSpaceManagerDisposed</c> resource string.</summary>
    internal static string DataSpaceManagerDisposed => Required(nameof(DataSpaceManagerDisposed));

    /// <summary>Gets the <c>DataSpaceMapEntryInvalid</c> resource string.</summary>
    internal static string DataSpaceMapEntryInvalid => Required(nameof(DataSpaceMapEntryInvalid));

    /// <summary>Gets the <c>FileAccessInvalid</c> resource string.</summary>
    internal static string FileAccessInvalid => Required(nameof(FileAccessInvalid));

    /// <summary>Gets the <c>FileAlreadyExists</c> resource string.</summary>
    internal static string FileAlreadyExists => Required(nameof(FileAlreadyExists));

    /// <summary>Gets the <c>FileModeUnsupported</c> resource string.</summary>
    internal static string FileModeUnsupported => Required(nameof(FileModeUnsupported));

    /// <summary>Gets the <c>FileModeInvalid</c> resource string.</summary>
    internal static string FileModeInvalid => Required(nameof(FileModeInvalid));

    /// <summary>Gets the <c>FileShareUnsupported</c> resource string.</summary>
    internal static string FileShareUnsupported => Required(nameof(FileShareUnsupported));

    /// <summary>Gets the <c>FileShareInvalid</c> resource string.</summary>
    internal static string FileShareInvalid => Required(nameof(FileShareInvalid));

    /// <summary>Gets the <c>ILockBytesStreamMustSeek</c> resource string.</summary>
    internal static string ILockBytesStreamMustSeek => Required(nameof(ILockBytesStreamMustSeek));

    /// <summary>Gets the <c>InvalidArgumentValue</c> resource string.</summary>
    internal static string InvalidArgumentValue => Required(nameof(InvalidArgumentValue));

    /// <summary>Gets the <c>InvalidStringFormat</c> resource string.</summary>
    internal static string InvalidStringFormat => Required(nameof(InvalidStringFormat));

    /// <summary>Gets the <c>NameAlreadyInUse</c> resource string.</summary>
    internal static string NameAlreadyInUse => Required(nameof(NameAlreadyInUse));

    /// <summary>Gets the <c>NameCanNotHaveDelimiter</c> resource string.</summary>
    internal static string NameCanNotHaveDelimiter => Required(nameof(NameCanNotHaveDelimiter));

    /// <summary>Gets the <c>NamedAPIFailure</c> resource string.</summary>
    internal static string NamedAPIFailure => Required(nameof(NamedAPIFailure));

    /// <summary>Gets the <c>NYIDefault</c> resource string.</summary>
    internal static string NYIDefault => Required(nameof(NYIDefault));

    /// <summary>Gets the <c>PathHasEmptyElement</c> resource string.</summary>
    internal static string PathHasEmptyElement => Required(nameof(PathHasEmptyElement));

    /// <summary>Gets the <c>SeekFailed</c> resource string.</summary>
    internal static string SeekFailed => Required(nameof(SeekFailed));

    /// <summary>Gets the <c>SeekNegative</c> resource string.</summary>
    internal static string SeekNegative => Required(nameof(SeekNegative));

    /// <summary>Gets the <c>SeekOriginInvalid</c> resource string.</summary>
    internal static string SeekOriginInvalid => Required(nameof(SeekOriginInvalid));

    /// <summary>Gets the <c>StorageFlagsUnsupported</c> resource string.</summary>
    internal static string StorageFlagsUnsupported => Required(nameof(StorageFlagsUnsupported));

    /// <summary>Gets the <c>StorageAlreadyExist</c> resource string.</summary>
    internal static string StorageAlreadyExist => Required(nameof(StorageAlreadyExist));

    /// <summary>Gets the <c>StreamAlreadyExist</c> resource string.</summary>
    internal static string StreamAlreadyExist => Required(nameof(StreamAlreadyExist));

    /// <summary>Gets the <c>StorageInfoDisposed</c> resource string.</summary>
    internal static string StorageInfoDisposed => Required(nameof(StorageInfoDisposed));

    /// <summary>Gets the <c>StorageNotExist</c> resource string.</summary>
    internal static string StorageNotExist => Required(nameof(StorageNotExist));

    /// <summary>Gets the <c>StorageRootDisposed</c> resource string.</summary>
    internal static string StorageRootDisposed => Required(nameof(StorageRootDisposed));

    /// <summary>Gets the <c>StreamInfoDisposed</c> resource string.</summary>
    internal static string StreamInfoDisposed => Required(nameof(StreamInfoDisposed));

    /// <summary>Gets the <c>StreamLengthNegative</c> resource string.</summary>
    internal static string StreamLengthNegative => Required(nameof(StreamLengthNegative));

    /// <summary>Gets the <c>StreamNotExist</c> resource string.</summary>
    internal static string StreamNotExist => Required(nameof(StreamNotExist));

    /// <summary>Gets the <c>StreamNameNotValid</c> resource string.</summary>
    internal static string StreamNameNotValid => Required(nameof(StreamNameNotValid));

    /// <summary>Gets the <c>StringCanNotBeReservedName</c> resource string.</summary>
    internal static string StringCanNotBeReservedName => Required(nameof(StringCanNotBeReservedName));

    /// <summary>Gets the <c>TimeStampNotAvailable</c> resource string.</summary>
    internal static string TimeStampNotAvailable => Required(nameof(TimeStampNotAvailable));

    /// <summary>Gets the <c>TransformLabelInUse</c> resource string.</summary>
    internal static string TransformLabelInUse => Required(nameof(TransformLabelInUse));

    /// <summary>Gets the <c>TransformLabelUndefined</c> resource string.</summary>
    internal static string TransformLabelUndefined => Required(nameof(TransformLabelUndefined));

    /// <summary>Gets the <c>TransformObjectImplementIDataTransform</c> resource string.</summary>
    internal static string TransformObjectImplementIDataTransform => Required(nameof(TransformObjectImplementIDataTransform));

    /// <summary>Gets the <c>TransformObjectInitFailed</c> resource string.</summary>
    internal static string TransformObjectInitFailed => Required(nameof(TransformObjectInitFailed));

    /// <summary>Gets the <c>TransformTypeUnsupported</c> resource string.</summary>
    internal static string TransformTypeUnsupported => Required(nameof(TransformTypeUnsupported));

    /// <summary>Gets the <c>TransformStackValid</c> resource string.</summary>
    internal static string TransformStackValid => Required(nameof(TransformStackValid));

    /// <summary>Gets the <c>UnableToCreateOnStream</c> resource string.</summary>
    internal static string UnableToCreateOnStream => Required(nameof(UnableToCreateOnStream));

    /// <summary>Gets the <c>UnableToCreateStorage</c> resource string.</summary>
    internal static string UnableToCreateStorage => Required(nameof(UnableToCreateStorage));

    /// <summary>Gets the <c>UnableToCreateStream</c> resource string.</summary>
    internal static string UnableToCreateStream => Required(nameof(UnableToCreateStream));

    /// <summary>Gets the <c>UnableToOpenStream</c> resource string.</summary>
    internal static string UnableToOpenStream => Required(nameof(UnableToOpenStream));

    /// <summary>Gets the <c>UnsupportedTypeEncounteredWhenBuildingStgEnum</c> resource string.</summary>
    internal static string UnsupportedTypeEncounteredWhenBuildingStgEnum => Required(nameof(UnsupportedTypeEncounteredWhenBuildingStgEnum));

    /// <summary>Gets the <c>WriteFailure</c> resource string.</summary>
    internal static string WriteFailure => Required(nameof(WriteFailure));

    /// <summary>Gets the <c>WriteOnlyUnsupported</c> resource string.</summary>
    internal static string WriteOnlyUnsupported => Required(nameof(WriteOnlyUnsupported));

    /// <summary>Gets the <c>CanNotCompareDiffTypes</c> resource string.</summary>
    internal static string CanNotCompareDiffTypes => Required(nameof(CanNotCompareDiffTypes));

    /// <summary>Gets the <c>CFRCorrupt</c> resource string.</summary>
    internal static string CFRCorrupt => Required(nameof(CFRCorrupt));

    /// <summary>Gets the <c>CFRCorruptMultiStream</c> resource string.</summary>
    internal static string CFRCorruptMultiStream => Required(nameof(CFRCorruptMultiStream));

    /// <summary>Gets the <c>CFRCorruptStgFollowStm</c> resource string.</summary>
    internal static string CFRCorruptStgFollowStm => Required(nameof(CFRCorruptStgFollowStm));

    /// <summary>Gets the <c>DelimiterLeading</c> resource string.</summary>
    internal static string DelimiterLeading => Required(nameof(DelimiterLeading));

    /// <summary>Gets the <c>UnknownReferenceComponentType</c> resource string.</summary>
    internal static string UnknownReferenceComponentType => Required(nameof(UnknownReferenceComponentType));

    /// <summary>Gets the <c>UnknownReferenceSerialize</c> resource string.</summary>
    internal static string UnknownReferenceSerialize => Required(nameof(UnknownReferenceSerialize));

    /// <summary>Gets the <c>MalformedCompoundFilePath</c> resource string.</summary>
    internal static string MalformedCompoundFilePath => Required(nameof(MalformedCompoundFilePath));

    /// <summary>Gets the <c>CannotMakeStreamLengthNegative</c> resource string.</summary>
    internal static string CannotMakeStreamLengthNegative => Required(nameof(CannotMakeStreamLengthNegative));

    /// <summary>Gets the <c>CorruptStream</c> resource string.</summary>
    internal static string CorruptStream => Required(nameof(CorruptStream));

    /// <summary>Gets the <c>ReadNotSupported</c> resource string.</summary>
    internal static string ReadNotSupported => Required(nameof(ReadNotSupported));

    /// <summary>Gets the <c>SeekNotSupported</c> resource string.</summary>
    internal static string SeekNotSupported => Required(nameof(SeekNotSupported));

    /// <summary>Gets the <c>SetLengthNotSupported</c> resource string.</summary>
    internal static string SetLengthNotSupported => Required(nameof(SetLengthNotSupported));

    /// <summary>Gets the <c>SetPositionNotSupported</c> resource string.</summary>
    internal static string SetPositionNotSupported => Required(nameof(SetPositionNotSupported));

    /// <summary>Gets the <c>WriteNotSupported</c> resource string.</summary>
    internal static string WriteNotSupported => Required(nameof(WriteNotSupported));

    /// <summary>Gets the <c>ZLibVersionError</c> resource string.</summary>
    internal static string ZLibVersionError => Required(nameof(ZLibVersionError));

    /// <summary>Gets the <c>ExpectedVersionPairObject</c> resource string.</summary>
    internal static string ExpectedVersionPairObject => Required(nameof(ExpectedVersionPairObject));

    /// <summary>Gets the <c>VersionNumberComponentNegative</c> resource string.</summary>
    internal static string VersionNumberComponentNegative => Required(nameof(VersionNumberComponentNegative));

    /// <summary>Gets the <c>ZeroLengthFeatureID</c> resource string.</summary>
    internal static string ZeroLengthFeatureID => Required(nameof(ZeroLengthFeatureID));

    /// <summary>Gets the <c>VersionStreamMissing</c> resource string.</summary>
    internal static string VersionStreamMissing => Required(nameof(VersionStreamMissing));

    /// <summary>Gets the <c>VersionUpdateFailure</c> resource string.</summary>
    internal static string VersionUpdateFailure => Required(nameof(VersionUpdateFailure));

    /// <summary>Gets the <c>CannotRemoveSignatureFromReadOnlyFile</c> resource string.</summary>
    internal static string CannotRemoveSignatureFromReadOnlyFile => Required(nameof(CannotRemoveSignatureFromReadOnlyFile));

    /// <summary>Gets the <c>CannotSignReadOnlyFile</c> resource string.</summary>
    internal static string CannotSignReadOnlyFile => Required(nameof(CannotSignReadOnlyFile));

    /// <summary>Gets the <c>DigSigCannotLocateCertificate</c> resource string.</summary>
    internal static string DigSigCannotLocateCertificate => Required(nameof(DigSigCannotLocateCertificate));

    /// <summary>Gets the <c>DigSigDuplicateCertificate</c> resource string.</summary>
    internal static string DigSigDuplicateCertificate => Required(nameof(DigSigDuplicateCertificate));

    /// <summary>Gets the <c>CertSelectionDialogTitle</c> resource string.</summary>
    internal static string CertSelectionDialogTitle => Required(nameof(CertSelectionDialogTitle));

    /// <summary>Gets the <c>CertSelectionDialogMessage</c> resource string.</summary>
    internal static string CertSelectionDialogMessage => Required(nameof(CertSelectionDialogMessage));

    /// <summary>Gets the <c>DuplicateSignature</c> resource string.</summary>
    internal static string DuplicateSignature => Required(nameof(DuplicateSignature));

    /// <summary>Gets the <c>XmlSignatureParseError</c> resource string.</summary>
    internal static string XmlSignatureParseError => Required(nameof(XmlSignatureParseError));

    /// <summary>Gets the <c>RequiredXmlAttributeMissing</c> resource string.</summary>
    internal static string RequiredXmlAttributeMissing => Required(nameof(RequiredXmlAttributeMissing));

    /// <summary>Gets the <c>UnexpectedXmlTag</c> resource string.</summary>
    internal static string UnexpectedXmlTag => Required(nameof(UnexpectedXmlTag));

    /// <summary>Gets the <c>RequiredTagNotFound</c> resource string.</summary>
    internal static string RequiredTagNotFound => Required(nameof(RequiredTagNotFound));

    /// <summary>Gets the <c>PackageSignatureObjectTagRequired</c> resource string.</summary>
    internal static string PackageSignatureObjectTagRequired => Required(nameof(PackageSignatureObjectTagRequired));

    /// <summary>Gets the <c>PackageSignatureReferenceTagRequired</c> resource string.</summary>
    internal static string PackageSignatureReferenceTagRequired => Required(nameof(PackageSignatureReferenceTagRequired));

    /// <summary>Gets the <c>MoreThanOnePackageSpecificReference</c> resource string.</summary>
    internal static string MoreThanOnePackageSpecificReference => Required(nameof(MoreThanOnePackageSpecificReference));

    /// <summary>Gets the <c>InvalidUriAttribute</c> resource string.</summary>
    internal static string InvalidUriAttribute => Required(nameof(InvalidUriAttribute));

    /// <summary>Gets the <c>NoCounterSignUnsignedContainer</c> resource string.</summary>
    internal static string NoCounterSignUnsignedContainer => Required(nameof(NoCounterSignUnsignedContainer));

    /// <summary>Gets the <c>BadSignatureTimeFormatString</c> resource string.</summary>
    internal static string BadSignatureTimeFormatString => Required(nameof(BadSignatureTimeFormatString));

    /// <summary>Gets the <c>PackageSignatureCorruption</c> resource string.</summary>
    internal static string PackageSignatureCorruption => Required(nameof(PackageSignatureCorruption));

    /// <summary>Gets the <c>UnsupportedHashAlgorithm</c> resource string.</summary>
    internal static string UnsupportedHashAlgorithm => Required(nameof(UnsupportedHashAlgorithm));

    /// <summary>Gets the <c>RelationshipTransformNotFollowedByCanonicalizationTransform</c> resource string.</summary>
    internal static string RelationshipTransformNotFollowedByCanonicalizationTransform => Required(nameof(RelationshipTransformNotFollowedByCanonicalizationTransform));

    /// <summary>Gets the <c>MultipleRelationshipTransformsFound</c> resource string.</summary>
    internal static string MultipleRelationshipTransformsFound => Required(nameof(MultipleRelationshipTransformsFound));

    /// <summary>Gets the <c>UnsupportedTransformAlgorithm</c> resource string.</summary>
    internal static string UnsupportedTransformAlgorithm => Required(nameof(UnsupportedTransformAlgorithm));

    /// <summary>Gets the <c>UnsupportedCanonicalizationMethod</c> resource string.</summary>
    internal static string UnsupportedCanonicalizationMethod => Required(nameof(UnsupportedCanonicalizationMethod));

    /// <summary>Gets the <c>HashAlgorithmMustBeReusable</c> resource string.</summary>
    internal static string HashAlgorithmMustBeReusable => Required(nameof(HashAlgorithmMustBeReusable));

    /// <summary>Gets the <c>PartReferenceUriMalformed</c> resource string.</summary>
    internal static string PartReferenceUriMalformed => Required(nameof(PartReferenceUriMalformed));

    /// <summary>Gets the <c>SignatureOriginNotFound</c> resource string.</summary>
    internal static string SignatureOriginNotFound => Required(nameof(SignatureOriginNotFound));

    /// <summary>Gets the <c>MultipleSignatureOrigins</c> resource string.</summary>
    internal static string MultipleSignatureOrigins => Required(nameof(MultipleSignatureOrigins));

    /// <summary>Gets the <c>NothingToSign</c> resource string.</summary>
    internal static string NothingToSign => Required(nameof(NothingToSign));

    /// <summary>Gets the <c>SignatureDeleted</c> resource string.</summary>
    internal static string SignatureDeleted => Required(nameof(SignatureDeleted));

    /// <summary>Gets the <c>SignaturePackageObjectTagMustBeUnique</c> resource string.</summary>
    internal static string SignaturePackageObjectTagMustBeUnique => Required(nameof(SignaturePackageObjectTagMustBeUnique));

    /// <summary>Gets the <c>PackageSpecificReferenceTagMustBeUnique</c> resource string.</summary>
    internal static string PackageSpecificReferenceTagMustBeUnique => Required(nameof(PackageSpecificReferenceTagMustBeUnique));

    /// <summary>Gets the <c>SignatureObjectIdMustBeUnique</c> resource string.</summary>
    internal static string SignatureObjectIdMustBeUnique => Required(nameof(SignatureObjectIdMustBeUnique));

    /// <summary>Gets the <c>CanOnlyCounterSignSignatureParts</c> resource string.</summary>
    internal static string CanOnlyCounterSignSignatureParts => Required(nameof(CanOnlyCounterSignSignatureParts));

    /// <summary>Gets the <c>CertificatePartContentTypeMismatch</c> resource string.</summary>
    internal static string CertificatePartContentTypeMismatch => Required(nameof(CertificatePartContentTypeMismatch));

    /// <summary>Gets the <c>CertificateKeyTypeNotSupported</c> resource string.</summary>
    internal static string CertificateKeyTypeNotSupported => Required(nameof(CertificateKeyTypeNotSupported));

    /// <summary>Gets the <c>PartToSignMissing</c> resource string.</summary>
    internal static string PartToSignMissing => Required(nameof(PartToSignMissing));

    /// <summary>Gets the <c>DuplicateObjectId</c> resource string.</summary>
    internal static string DuplicateObjectId => Required(nameof(DuplicateObjectId));

    /// <summary>Gets the <c>CallbackParameterInvalid</c> resource string.</summary>
    internal static string CallbackParameterInvalid => Required(nameof(CallbackParameterInvalid));

    /// <summary>Gets the <c>CannotChangePublishLicense</c> resource string.</summary>
    internal static string CannotChangePublishLicense => Required(nameof(CannotChangePublishLicense));

    /// <summary>Gets the <c>CannotChangeCryptoProvider</c> resource string.</summary>
    internal static string CannotChangeCryptoProvider => Required(nameof(CannotChangeCryptoProvider));

    /// <summary>Gets the <c>ExcessiveLengthPrefix</c> resource string.</summary>
    internal static string ExcessiveLengthPrefix => Required(nameof(ExcessiveLengthPrefix));

    /// <summary>Gets the <c>InvalidAuthenticationTypeString</c> resource string.</summary>
    internal static string InvalidAuthenticationTypeString => Required(nameof(InvalidAuthenticationTypeString));

    /// <summary>Gets the <c>InvalidDocumentPropertyType</c> resource string.</summary>
    internal static string InvalidDocumentPropertyType => Required(nameof(InvalidDocumentPropertyType));

    /// <summary>Gets the <c>InvalidDocumentPropertyVariantType</c> resource string.</summary>
    internal static string InvalidDocumentPropertyVariantType => Required(nameof(InvalidDocumentPropertyVariantType));

    /// <summary>Gets the <c>InvalidTypePrefixedUserName</c> resource string.</summary>
    internal static string InvalidTypePrefixedUserName => Required(nameof(InvalidTypePrefixedUserName));

    /// <summary>Gets the <c>InvalidTransformFeatureName</c> resource string.</summary>
    internal static string InvalidTransformFeatureName => Required(nameof(InvalidTransformFeatureName));

    /// <summary>Gets the <c>PackageNotFound</c> resource string.</summary>
    internal static string PackageNotFound => Required(nameof(PackageNotFound));

    /// <summary>Gets the <c>NoPublishLicenseStream</c> resource string.</summary>
    internal static string NoPublishLicenseStream => Required(nameof(NoPublishLicenseStream));

    /// <summary>Gets the <c>NoUseLicenseStorage</c> resource string.</summary>
    internal static string NoUseLicenseStorage => Required(nameof(NoUseLicenseStorage));

    /// <summary>Gets the <c>ReaderVersionError</c> resource string.</summary>
    internal static string ReaderVersionError => Required(nameof(ReaderVersionError));

    /// <summary>Gets the <c>PublishLicenseStreamCorrupt</c> resource string.</summary>
    internal static string PublishLicenseStreamCorrupt => Required(nameof(PublishLicenseStreamCorrupt));

    /// <summary>Gets the <c>RightsManagementEncryptionTransformNotFound</c> resource string.</summary>
    internal static string RightsManagementEncryptionTransformNotFound => Required(nameof(RightsManagementEncryptionTransformNotFound));

    /// <summary>Gets the <c>MultipleRightsManagementEncryptionTransformFound</c> resource string.</summary>
    internal static string MultipleRightsManagementEncryptionTransformFound => Required(nameof(MultipleRightsManagementEncryptionTransformFound));

    /// <summary>Gets the <c>StreamNeedsReadWriteAccess</c> resource string.</summary>
    internal static string StreamNeedsReadWriteAccess => Required(nameof(StreamNeedsReadWriteAccess));

    /// <summary>Gets the <c>CryptoProviderCanNotDecrypt</c> resource string.</summary>
    internal static string CryptoProviderCanNotDecrypt => Required(nameof(CryptoProviderCanNotDecrypt));

    /// <summary>Gets the <c>CryptoProviderCanNotMergeBlocks</c> resource string.</summary>
    internal static string CryptoProviderCanNotMergeBlocks => Required(nameof(CryptoProviderCanNotMergeBlocks));

    /// <summary>Gets the <c>EncryptedPackageEnvelopeDisposed</c> resource string.</summary>
    internal static string EncryptedPackageEnvelopeDisposed => Required(nameof(EncryptedPackageEnvelopeDisposed));

    /// <summary>Gets the <c>CryptoProviderDisposed</c> resource string.</summary>
    internal static string CryptoProviderDisposed => Required(nameof(CryptoProviderDisposed));

    /// <summary>Gets the <c>UpdaterVersionError</c> resource string.</summary>
    internal static string UpdaterVersionError => Required(nameof(UpdaterVersionError));

    /// <summary>Gets the <c>CryptoProviderIsNotReady</c> resource string.</summary>
    internal static string CryptoProviderIsNotReady => Required(nameof(CryptoProviderIsNotReady));

    /// <summary>Gets the <c>UseLicenseStreamCorrupt</c> resource string.</summary>
    internal static string UseLicenseStreamCorrupt => Required(nameof(UseLicenseStreamCorrupt));

    /// <summary>Gets the <c>EncryptedDataStreamCorrupt</c> resource string.</summary>
    internal static string EncryptedDataStreamCorrupt => Required(nameof(EncryptedDataStreamCorrupt));

    /// <summary>Gets the <c>UnknownDocumentProperty</c> resource string.</summary>
    internal static string UnknownDocumentProperty => Required(nameof(UnknownDocumentProperty));

    /// <summary>Gets the <c>WrongDocumentPropertyVariantType</c> resource string.</summary>
    internal static string WrongDocumentPropertyVariantType => Required(nameof(WrongDocumentPropertyVariantType));

    /// <summary>Gets the <c>UserHasNoClientLicensorCert</c> resource string.</summary>
    internal static string UserHasNoClientLicensorCert => Required(nameof(UserHasNoClientLicensorCert));

    /// <summary>Gets the <c>PublishLicenseStreamHeaderTooLong</c> resource string.</summary>
    internal static string PublishLicenseStreamHeaderTooLong => Required(nameof(PublishLicenseStreamHeaderTooLong));

    /// <summary>Gets the <c>OnlyPassportOrWindowsAuthenticatedUsersAreAllowed</c> resource string.</summary>
    internal static string OnlyPassportOrWindowsAuthenticatedUsersAreAllowed => Required(nameof(OnlyPassportOrWindowsAuthenticatedUsersAreAllowed));

    /// <summary>Gets the <c>RmExceptionGenericMessage</c> resource string.</summary>
    internal static string RmExceptionGenericMessage => Required(nameof(RmExceptionGenericMessage));

    /// <summary>Gets the <c>RmExceptionInvalidLicense</c> resource string.</summary>
    internal static string RmExceptionInvalidLicense => Required(nameof(RmExceptionInvalidLicense));

    /// <summary>Gets the <c>RmExceptionInfoNotInLicense</c> resource string.</summary>
    internal static string RmExceptionInfoNotInLicense => Required(nameof(RmExceptionInfoNotInLicense));

    /// <summary>Gets the <c>RmExceptionInvalidLicenseSignature</c> resource string.</summary>
    internal static string RmExceptionInvalidLicenseSignature => Required(nameof(RmExceptionInvalidLicenseSignature));

    /// <summary>Gets the <c>RmExceptionEncryptionNotPermitted</c> resource string.</summary>
    internal static string RmExceptionEncryptionNotPermitted => Required(nameof(RmExceptionEncryptionNotPermitted));

    /// <summary>Gets the <c>RmExceptionRightNotGranted</c> resource string.</summary>
    internal static string RmExceptionRightNotGranted => Required(nameof(RmExceptionRightNotGranted));

    /// <summary>Gets the <c>RmExceptionInvalidVersion</c> resource string.</summary>
    internal static string RmExceptionInvalidVersion => Required(nameof(RmExceptionInvalidVersion));

    /// <summary>Gets the <c>RmExceptionInvalidEncodingType</c> resource string.</summary>
    internal static string RmExceptionInvalidEncodingType => Required(nameof(RmExceptionInvalidEncodingType));

    /// <summary>Gets the <c>RmExceptionInvalidNumericalValue</c> resource string.</summary>
    internal static string RmExceptionInvalidNumericalValue => Required(nameof(RmExceptionInvalidNumericalValue));

    /// <summary>Gets the <c>RmExceptionInvalidAlgorithmType</c> resource string.</summary>
    internal static string RmExceptionInvalidAlgorithmType => Required(nameof(RmExceptionInvalidAlgorithmType));

    /// <summary>Gets the <c>RmExceptionEnvironmentNotLoaded</c> resource string.</summary>
    internal static string RmExceptionEnvironmentNotLoaded => Required(nameof(RmExceptionEnvironmentNotLoaded));

    /// <summary>Gets the <c>RmExceptionEnvironmentCannotLoad</c> resource string.</summary>
    internal static string RmExceptionEnvironmentCannotLoad => Required(nameof(RmExceptionEnvironmentCannotLoad));

    /// <summary>Gets the <c>RmExceptionTooManyLoadedEnvironments</c> resource string.</summary>
    internal static string RmExceptionTooManyLoadedEnvironments => Required(nameof(RmExceptionTooManyLoadedEnvironments));

    /// <summary>Gets the <c>RmExceptionIncompatibleObjects</c> resource string.</summary>
    internal static string RmExceptionIncompatibleObjects => Required(nameof(RmExceptionIncompatibleObjects));

    /// <summary>Gets the <c>RmExceptionLibraryFail</c> resource string.</summary>
    internal static string RmExceptionLibraryFail => Required(nameof(RmExceptionLibraryFail));

    /// <summary>Gets the <c>RmExceptionEnablingPrincipalFailure</c> resource string.</summary>
    internal static string RmExceptionEnablingPrincipalFailure => Required(nameof(RmExceptionEnablingPrincipalFailure));

    /// <summary>Gets the <c>RmExceptionInfoNotPresent</c> resource string.</summary>
    internal static string RmExceptionInfoNotPresent => Required(nameof(RmExceptionInfoNotPresent));

    /// <summary>Gets the <c>RmExceptionBadGetInfoQuery</c> resource string.</summary>
    internal static string RmExceptionBadGetInfoQuery => Required(nameof(RmExceptionBadGetInfoQuery));

    /// <summary>Gets the <c>RmExceptionKeyTypeUnsupported</c> resource string.</summary>
    internal static string RmExceptionKeyTypeUnsupported => Required(nameof(RmExceptionKeyTypeUnsupported));

    /// <summary>Gets the <c>RmExceptionCryptoOperationUnsupported</c> resource string.</summary>
    internal static string RmExceptionCryptoOperationUnsupported => Required(nameof(RmExceptionCryptoOperationUnsupported));

    /// <summary>Gets the <c>RmExceptionClockRollbackDetected</c> resource string.</summary>
    internal static string RmExceptionClockRollbackDetected => Required(nameof(RmExceptionClockRollbackDetected));

    /// <summary>Gets the <c>RmExceptionQueryReportsNoResults</c> resource string.</summary>
    internal static string RmExceptionQueryReportsNoResults => Required(nameof(RmExceptionQueryReportsNoResults));

    /// <summary>Gets the <c>RmExceptionUnexpectedException</c> resource string.</summary>
    internal static string RmExceptionUnexpectedException => Required(nameof(RmExceptionUnexpectedException));

    /// <summary>Gets the <c>RmExceptionBindValidityTimeViolated</c> resource string.</summary>
    internal static string RmExceptionBindValidityTimeViolated => Required(nameof(RmExceptionBindValidityTimeViolated));

    /// <summary>Gets the <c>RmExceptionBrokenCertChain</c> resource string.</summary>
    internal static string RmExceptionBrokenCertChain => Required(nameof(RmExceptionBrokenCertChain));

    /// <summary>Gets the <c>RmExceptionBindPolicyViolation</c> resource string.</summary>
    internal static string RmExceptionBindPolicyViolation => Required(nameof(RmExceptionBindPolicyViolation));

    /// <summary>Gets the <c>RmExceptionManifestPolicyViolation</c> resource string.</summary>
    internal static string RmExceptionManifestPolicyViolation => Required(nameof(RmExceptionManifestPolicyViolation));

    /// <summary>Gets the <c>RmExceptionBindRevokedLicense</c> resource string.</summary>
    internal static string RmExceptionBindRevokedLicense => Required(nameof(RmExceptionBindRevokedLicense));

    /// <summary>Gets the <c>RmExceptionBindRevokedIssuer</c> resource string.</summary>
    internal static string RmExceptionBindRevokedIssuer => Required(nameof(RmExceptionBindRevokedIssuer));

    /// <summary>Gets the <c>RmExceptionBindRevokedPrincipal</c> resource string.</summary>
    internal static string RmExceptionBindRevokedPrincipal => Required(nameof(RmExceptionBindRevokedPrincipal));

    /// <summary>Gets the <c>RmExceptionBindRevokedResource</c> resource string.</summary>
    internal static string RmExceptionBindRevokedResource => Required(nameof(RmExceptionBindRevokedResource));

    /// <summary>Gets the <c>RmExceptionBindRevokedModule</c> resource string.</summary>
    internal static string RmExceptionBindRevokedModule => Required(nameof(RmExceptionBindRevokedModule));

    /// <summary>Gets the <c>RmExceptionBindContentNotInEndUseLicense</c> resource string.</summary>
    internal static string RmExceptionBindContentNotInEndUseLicense => Required(nameof(RmExceptionBindContentNotInEndUseLicense));

    /// <summary>Gets the <c>RmExceptionBindAccessPrincipalNotEnabling</c> resource string.</summary>
    internal static string RmExceptionBindAccessPrincipalNotEnabling => Required(nameof(RmExceptionBindAccessPrincipalNotEnabling));

    /// <summary>Gets the <c>RmExceptionBindAccessUnsatisfied</c> resource string.</summary>
    internal static string RmExceptionBindAccessUnsatisfied => Required(nameof(RmExceptionBindAccessUnsatisfied));

    /// <summary>Gets the <c>RmExceptionBindIndicatedPrincipalMissing</c> resource string.</summary>
    internal static string RmExceptionBindIndicatedPrincipalMissing => Required(nameof(RmExceptionBindIndicatedPrincipalMissing));

    /// <summary>Gets the <c>RmExceptionBindMachineNotFoundInGroupIdentity</c> resource string.</summary>
    internal static string RmExceptionBindMachineNotFoundInGroupIdentity => Required(nameof(RmExceptionBindMachineNotFoundInGroupIdentity));

    /// <summary>Gets the <c>RmExceptionLibraryUnsupportedPlugIn</c> resource string.</summary>
    internal static string RmExceptionLibraryUnsupportedPlugIn => Required(nameof(RmExceptionLibraryUnsupportedPlugIn));

    /// <summary>Gets the <c>RmExceptionBindRevocationListStale</c> resource string.</summary>
    internal static string RmExceptionBindRevocationListStale => Required(nameof(RmExceptionBindRevocationListStale));

    /// <summary>Gets the <c>RmExceptionBindNoApplicableRevocationList</c> resource string.</summary>
    internal static string RmExceptionBindNoApplicableRevocationList => Required(nameof(RmExceptionBindNoApplicableRevocationList));

    /// <summary>Gets the <c>RmExceptionInvalidHandle</c> resource string.</summary>
    internal static string RmExceptionInvalidHandle => Required(nameof(RmExceptionInvalidHandle));

    /// <summary>Gets the <c>RmExceptionBindIntervalTimeViolated</c> resource string.</summary>
    internal static string RmExceptionBindIntervalTimeViolated => Required(nameof(RmExceptionBindIntervalTimeViolated));

    /// <summary>Gets the <c>RmExceptionBindNoSatisfiedRightsGroup</c> resource string.</summary>
    internal static string RmExceptionBindNoSatisfiedRightsGroup => Required(nameof(RmExceptionBindNoSatisfiedRightsGroup));

    /// <summary>Gets the <c>RmExceptionBindSpecifiedWorkMissing</c> resource string.</summary>
    internal static string RmExceptionBindSpecifiedWorkMissing => Required(nameof(RmExceptionBindSpecifiedWorkMissing));

    /// <summary>Gets the <c>RmExceptionNoMoreData</c> resource string.</summary>
    internal static string RmExceptionNoMoreData => Required(nameof(RmExceptionNoMoreData));

    /// <summary>Gets the <c>RmExceptionLicenseAcquisitionFailed</c> resource string.</summary>
    internal static string RmExceptionLicenseAcquisitionFailed => Required(nameof(RmExceptionLicenseAcquisitionFailed));

    /// <summary>Gets the <c>RmExceptionIdMismatch</c> resource string.</summary>
    internal static string RmExceptionIdMismatch => Required(nameof(RmExceptionIdMismatch));

    /// <summary>Gets the <c>RmExceptionTooManyCertificates</c> resource string.</summary>
    internal static string RmExceptionTooManyCertificates => Required(nameof(RmExceptionTooManyCertificates));

    /// <summary>Gets the <c>RmExceptionNoDistributionPointUrlFound</c> resource string.</summary>
    internal static string RmExceptionNoDistributionPointUrlFound => Required(nameof(RmExceptionNoDistributionPointUrlFound));

    /// <summary>Gets the <c>RmExceptionAlreadyInProgress</c> resource string.</summary>
    internal static string RmExceptionAlreadyInProgress => Required(nameof(RmExceptionAlreadyInProgress));

    /// <summary>Gets the <c>RmExceptionGroupIdentityNotSet</c> resource string.</summary>
    internal static string RmExceptionGroupIdentityNotSet => Required(nameof(RmExceptionGroupIdentityNotSet));

    /// <summary>Gets the <c>RmExceptionRecordNotFound</c> resource string.</summary>
    internal static string RmExceptionRecordNotFound => Required(nameof(RmExceptionRecordNotFound));

    /// <summary>Gets the <c>RmExceptionNoConnect</c> resource string.</summary>
    internal static string RmExceptionNoConnect => Required(nameof(RmExceptionNoConnect));

    /// <summary>Gets the <c>RmExceptionNoLicense</c> resource string.</summary>
    internal static string RmExceptionNoLicense => Required(nameof(RmExceptionNoLicense));

    /// <summary>Gets the <c>RmExceptionNeedsMachineActivation</c> resource string.</summary>
    internal static string RmExceptionNeedsMachineActivation => Required(nameof(RmExceptionNeedsMachineActivation));

    /// <summary>Gets the <c>RmExceptionNeedsGroupIdentityActivation</c> resource string.</summary>
    internal static string RmExceptionNeedsGroupIdentityActivation => Required(nameof(RmExceptionNeedsGroupIdentityActivation));

    /// <summary>Gets the <c>RmExceptionActivationFailed</c> resource string.</summary>
    internal static string RmExceptionActivationFailed => Required(nameof(RmExceptionActivationFailed));

    /// <summary>Gets the <c>RmExceptionAborted</c> resource string.</summary>
    internal static string RmExceptionAborted => Required(nameof(RmExceptionAborted));

    /// <summary>Gets the <c>RmExceptionOutOfQuota</c> resource string.</summary>
    internal static string RmExceptionOutOfQuota => Required(nameof(RmExceptionOutOfQuota));

    /// <summary>Gets the <c>RmExceptionAuthenticationFailed</c> resource string.</summary>
    internal static string RmExceptionAuthenticationFailed => Required(nameof(RmExceptionAuthenticationFailed));

    /// <summary>Gets the <c>RmExceptionServerError</c> resource string.</summary>
    internal static string RmExceptionServerError => Required(nameof(RmExceptionServerError));

    /// <summary>Gets the <c>RmExceptionInstallationFailed</c> resource string.</summary>
    internal static string RmExceptionInstallationFailed => Required(nameof(RmExceptionInstallationFailed));

    /// <summary>Gets the <c>RmExceptionHidCorrupted</c> resource string.</summary>
    internal static string RmExceptionHidCorrupted => Required(nameof(RmExceptionHidCorrupted));

    /// <summary>Gets the <c>RmExceptionInvalidServerResponse</c> resource string.</summary>
    internal static string RmExceptionInvalidServerResponse => Required(nameof(RmExceptionInvalidServerResponse));

    /// <summary>Gets the <c>RmExceptionServiceNotFound</c> resource string.</summary>
    internal static string RmExceptionServiceNotFound => Required(nameof(RmExceptionServiceNotFound));

    /// <summary>Gets the <c>RmExceptionUseDefault</c> resource string.</summary>
    internal static string RmExceptionUseDefault => Required(nameof(RmExceptionUseDefault));

    /// <summary>Gets the <c>RmExceptionServerNotFound</c> resource string.</summary>
    internal static string RmExceptionServerNotFound => Required(nameof(RmExceptionServerNotFound));

    /// <summary>Gets the <c>RmExceptionInvalidEmail</c> resource string.</summary>
    internal static string RmExceptionInvalidEmail => Required(nameof(RmExceptionInvalidEmail));

    /// <summary>Gets the <c>RmExceptionValidityTimeViolation</c> resource string.</summary>
    internal static string RmExceptionValidityTimeViolation => Required(nameof(RmExceptionValidityTimeViolation));

    /// <summary>Gets the <c>RmExceptionOutdatedModule</c> resource string.</summary>
    internal static string RmExceptionOutdatedModule => Required(nameof(RmExceptionOutdatedModule));

    /// <summary>Gets the <c>RmExceptionServiceMoved</c> resource string.</summary>
    internal static string RmExceptionServiceMoved => Required(nameof(RmExceptionServiceMoved));

    /// <summary>Gets the <c>RmExceptionServiceGone</c> resource string.</summary>
    internal static string RmExceptionServiceGone => Required(nameof(RmExceptionServiceGone));

    /// <summary>Gets the <c>RmExceptionAdEntryNotFound</c> resource string.</summary>
    internal static string RmExceptionAdEntryNotFound => Required(nameof(RmExceptionAdEntryNotFound));

    /// <summary>Gets the <c>RmExceptionNotAChain</c> resource string.</summary>
    internal static string RmExceptionNotAChain => Required(nameof(RmExceptionNotAChain));

    /// <summary>Gets the <c>RmExceptionRequestDenied</c> resource string.</summary>
    internal static string RmExceptionRequestDenied => Required(nameof(RmExceptionRequestDenied));

    /// <summary>Gets the <c>RmExceptionNotSet</c> resource string.</summary>
    internal static string RmExceptionNotSet => Required(nameof(RmExceptionNotSet));

    /// <summary>Gets the <c>RmExceptionMetadataNotSet</c> resource string.</summary>
    internal static string RmExceptionMetadataNotSet => Required(nameof(RmExceptionMetadataNotSet));

    /// <summary>Gets the <c>RmExceptionRevocationInfoNotSet</c> resource string.</summary>
    internal static string RmExceptionRevocationInfoNotSet => Required(nameof(RmExceptionRevocationInfoNotSet));

    /// <summary>Gets the <c>RmExceptionInvalidTimeInfo</c> resource string.</summary>
    internal static string RmExceptionInvalidTimeInfo => Required(nameof(RmExceptionInvalidTimeInfo));

    /// <summary>Gets the <c>RmExceptionRightNotSet</c> resource string.</summary>
    internal static string RmExceptionRightNotSet => Required(nameof(RmExceptionRightNotSet));

    /// <summary>Gets the <c>RmExceptionLicenseBindingToWindowsIdentityFailed</c> resource string.</summary>
    internal static string RmExceptionLicenseBindingToWindowsIdentityFailed => Required(nameof(RmExceptionLicenseBindingToWindowsIdentityFailed));

    /// <summary>Gets the <c>RmExceptionInvalidIssuanceLicenseTemplate</c> resource string.</summary>
    internal static string RmExceptionInvalidIssuanceLicenseTemplate => Required(nameof(RmExceptionInvalidIssuanceLicenseTemplate));

    /// <summary>Gets the <c>RmExceptionInvalidKeyLength</c> resource string.</summary>
    internal static string RmExceptionInvalidKeyLength => Required(nameof(RmExceptionInvalidKeyLength));

    /// <summary>Gets the <c>RmExceptionExpiredOfficialIssuanceLicenseTemplate</c> resource string.</summary>
    internal static string RmExceptionExpiredOfficialIssuanceLicenseTemplate => Required(nameof(RmExceptionExpiredOfficialIssuanceLicenseTemplate));

    /// <summary>Gets the <c>RmExceptionInvalidClientLicensorCertificate</c> resource string.</summary>
    internal static string RmExceptionInvalidClientLicensorCertificate => Required(nameof(RmExceptionInvalidClientLicensorCertificate));

    /// <summary>Gets the <c>RmExceptionHidInvalid</c> resource string.</summary>
    internal static string RmExceptionHidInvalid => Required(nameof(RmExceptionHidInvalid));

    /// <summary>Gets the <c>RmExceptionEmailNotVerified</c> resource string.</summary>
    internal static string RmExceptionEmailNotVerified => Required(nameof(RmExceptionEmailNotVerified));

    /// <summary>Gets the <c>RmExceptionDebuggerDetected</c> resource string.</summary>
    internal static string RmExceptionDebuggerDetected => Required(nameof(RmExceptionDebuggerDetected));

    /// <summary>Gets the <c>RmExceptionInvalidLockboxType</c> resource string.</summary>
    internal static string RmExceptionInvalidLockboxType => Required(nameof(RmExceptionInvalidLockboxType));

    /// <summary>Gets the <c>RmExceptionInvalidLockboxPath</c> resource string.</summary>
    internal static string RmExceptionInvalidLockboxPath => Required(nameof(RmExceptionInvalidLockboxPath));

    /// <summary>Gets the <c>RmExceptionInvalidRegistryPath</c> resource string.</summary>
    internal static string RmExceptionInvalidRegistryPath => Required(nameof(RmExceptionInvalidRegistryPath));

    /// <summary>Gets the <c>RmExceptionNoAesCryptoProvider</c> resource string.</summary>
    internal static string RmExceptionNoAesCryptoProvider => Required(nameof(RmExceptionNoAesCryptoProvider));

    /// <summary>Gets the <c>RmExceptionGlobalOptionAlreadySet</c> resource string.</summary>
    internal static string RmExceptionGlobalOptionAlreadySet => Required(nameof(RmExceptionGlobalOptionAlreadySet));

    /// <summary>Gets the <c>RmExceptionOwnerLicenseNotFound</c> resource string.</summary>
    internal static string RmExceptionOwnerLicenseNotFound => Required(nameof(RmExceptionOwnerLicenseNotFound));

    /// <summary>Gets the <c>CorruptedData</c> resource string.</summary>
    internal static string CorruptedData => Required(nameof(CorruptedData));

    /// <summary>Gets the <c>URIShouldNotBeAbsolute</c> resource string.</summary>
    internal static string URIShouldNotBeAbsolute => Required(nameof(URIShouldNotBeAbsolute));

    /// <summary>Gets the <c>NotAValidXmlIdString</c> resource string.</summary>
    internal static string NotAValidXmlIdString => Required(nameof(NotAValidXmlIdString));

    /// <summary>Gets the <c>PartUriShouldStartWithForwardSlash</c> resource string.</summary>
    internal static string PartUriShouldStartWithForwardSlash => Required(nameof(PartUriShouldStartWithForwardSlash));

    /// <summary>Gets the <c>PartUriShouldNotEndWithForwardSlash</c> resource string.</summary>
    internal static string PartUriShouldNotEndWithForwardSlash => Required(nameof(PartUriShouldNotEndWithForwardSlash));

    /// <summary>Gets the <c>PartUriIsEmpty</c> resource string.</summary>
    internal static string PartUriIsEmpty => Required(nameof(PartUriIsEmpty));

    /// <summary>Gets the <c>InvalidPartUri</c> resource string.</summary>
    internal static string InvalidPartUri => Required(nameof(InvalidPartUri));

    /// <summary>Gets the <c>NotAValidRelationshipPartUri</c> resource string.</summary>
    internal static string NotAValidRelationshipPartUri => Required(nameof(NotAValidRelationshipPartUri));

    /// <summary>Gets the <c>PartUriCannotHaveAFragment</c> resource string.</summary>
    internal static string PartUriCannotHaveAFragment => Required(nameof(PartUriCannotHaveAFragment));

    /// <summary>Gets the <c>PartUriShouldNotStartWithTwoForwardSlashes</c> resource string.</summary>
    internal static string PartUriShouldNotStartWithTwoForwardSlashes => Required(nameof(PartUriShouldNotStartWithTwoForwardSlashes));

    /// <summary>Gets the <c>StreamObjectDisposed</c> resource string.</summary>
    internal static string StreamObjectDisposed => Required(nameof(StreamObjectDisposed));

    /// <summary>Gets the <c>StorageBasedPackagePropertiesDiposed</c> resource string.</summary>
    internal static string StorageBasedPackagePropertiesDiposed => Required(nameof(StorageBasedPackagePropertiesDiposed));

    /// <summary>Gets the <c>ServiceTypeAlreadyAdded</c> resource string.</summary>
    internal static string ServiceTypeAlreadyAdded => Required(nameof(ServiceTypeAlreadyAdded));

    /// <summary>Gets the <c>CannotChangeAfterSealed</c> resource string.</summary>
    internal static string CannotChangeAfterSealed => Required(nameof(CannotChangeAfterSealed));

    /// <summary>Gets the <c>CurrentChangingCannotBeCanceled</c> resource string.</summary>
    internal static string CurrentChangingCannotBeCanceled => Required(nameof(CurrentChangingCannotBeCanceled));

    /// <summary>Gets the <c>NotSupported_ReadOnlyCollection</c> resource string.</summary>
    internal static string NotSupported_ReadOnlyCollection => Required(nameof(NotSupported_ReadOnlyCollection));

    /// <summary>Gets the <c>Arg_RankMultiDimNotSupported</c> resource string.</summary>
    internal static string Arg_RankMultiDimNotSupported => Required(nameof(Arg_RankMultiDimNotSupported));

    /// <summary>Gets the <c>Arg_NonZeroLowerBound</c> resource string.</summary>
    internal static string Arg_NonZeroLowerBound => Required(nameof(Arg_NonZeroLowerBound));

    /// <summary>Gets the <c>ArgumentOutOfRange_NeedNonNegNum</c> resource string.</summary>
    internal static string ArgumentOutOfRange_NeedNonNegNum => Required(nameof(ArgumentOutOfRange_NeedNonNegNum));

    /// <summary>Gets the <c>Arg_ArrayPlusOffTooSmall</c> resource string.</summary>
    internal static string Arg_ArrayPlusOffTooSmall => Required(nameof(Arg_ArrayPlusOffTooSmall));

    /// <summary>Gets the <c>Argument_InvalidArrayType</c> resource string.</summary>
    internal static string Argument_InvalidArrayType => Required(nameof(Argument_InvalidArrayType));

    /// <summary>Gets the <c>EventNotFound</c> resource string.</summary>
    internal static string EventNotFound => Required(nameof(EventNotFound));

    /// <summary>Gets the <c>ListenerDidNotHandleEvent</c> resource string.</summary>
    internal static string ListenerDidNotHandleEvent => Required(nameof(ListenerDidNotHandleEvent));

    /// <summary>Gets the <c>ListenerDidNotHandleEventDetail</c> resource string.</summary>
    internal static string ListenerDidNotHandleEventDetail => Required(nameof(ListenerDidNotHandleEventDetail));

    /// <summary>Gets the <c>ContentTypeCannotHaveLeadingTrailingLWS</c> resource string.</summary>
    internal static string ContentTypeCannotHaveLeadingTrailingLWS => Required(nameof(ContentTypeCannotHaveLeadingTrailingLWS));

    /// <summary>Gets the <c>InvalidTypeSubType</c> resource string.</summary>
    internal static string InvalidTypeSubType => Required(nameof(InvalidTypeSubType));

    /// <summary>Gets the <c>ExpectingParameterValuePairs</c> resource string.</summary>
    internal static string ExpectingParameterValuePairs => Required(nameof(ExpectingParameterValuePairs));

    /// <summary>Gets the <c>InvalidParameterValuePair</c> resource string.</summary>
    internal static string InvalidParameterValuePair => Required(nameof(InvalidParameterValuePair));

    /// <summary>Gets the <c>InvalidToken</c> resource string.</summary>
    internal static string InvalidToken => Required(nameof(InvalidToken));

    /// <summary>Gets the <c>InvalidParameterValue</c> resource string.</summary>
    internal static string InvalidParameterValue => Required(nameof(InvalidParameterValue));

    /// <summary>Gets the <c>InvalidLinearWhiteSpaceCharacter</c> resource string.</summary>
    internal static string InvalidLinearWhiteSpaceCharacter => Required(nameof(InvalidLinearWhiteSpaceCharacter));

    /// <summary>Gets the <c>ExpectingSemicolon</c> resource string.</summary>
    internal static string ExpectingSemicolon => Required(nameof(ExpectingSemicolon));

    /// <summary>Gets the <c>UnableToLocateResource</c> resource string.</summary>
    internal static string UnableToLocateResource => Required(nameof(UnableToLocateResource));

    /// <summary>Gets the <c>SplashScreenIsLoading</c> resource string.</summary>
    internal static string SplashScreenIsLoading => Required(nameof(SplashScreenIsLoading));

    /// <summary>Gets the <c>NameScopeNameNotEmptyString</c> resource string.</summary>
    internal static string NameScopeNameNotEmptyString => Required(nameof(NameScopeNameNotEmptyString));

    /// <summary>Gets the <c>NameScopeNameNotFound</c> resource string.</summary>
    internal static string NameScopeNameNotFound => Required(nameof(NameScopeNameNotFound));

    /// <summary>Gets the <c>NameScopeDuplicateNamesNotAllowed</c> resource string.</summary>
    internal static string NameScopeDuplicateNamesNotAllowed => Required(nameof(NameScopeDuplicateNamesNotAllowed));

    /// <summary>Gets the <c>NameScopeInvalidIdentifierName</c> resource string.</summary>
    internal static string NameScopeInvalidIdentifierName => Required(nameof(NameScopeInvalidIdentifierName));

    /// <summary>Gets the <c>Verify_ApartmentState</c> resource string.</summary>
    internal static string Verify_ApartmentState => Required(nameof(Verify_ApartmentState));

    /// <summary>Gets the <c>Verify_NeitherNullNorEmpty</c> resource string.</summary>
    internal static string Verify_NeitherNullNorEmpty => Required(nameof(Verify_NeitherNullNorEmpty));

    /// <summary>Gets the <c>Verify_AreNotEqual</c> resource string.</summary>
    internal static string Verify_AreNotEqual => Required(nameof(Verify_AreNotEqual));

    /// <summary>Gets the <c>Verify_FileExists</c> resource string.</summary>
    internal static string Verify_FileExists => Required(nameof(Verify_FileExists));

    /// <summary>Gets the <c>CompatibilityPreferencesSealed</c> resource string.</summary>
    internal static string CompatibilityPreferencesSealed => Required(nameof(CompatibilityPreferencesSealed));

    /// <summary>Gets the <c>CombinationOfAccessibilitySwitchesNotSupported</c> resource string.</summary>
    internal static string CombinationOfAccessibilitySwitchesNotSupported => Required(nameof(CombinationOfAccessibilitySwitchesNotSupported));

    /// <summary>Gets the <c>AccessibilitySwitchDependencyNotSatisfied</c> resource string.</summary>
    internal static string AccessibilitySwitchDependencyNotSatisfied => Required(nameof(AccessibilitySwitchDependencyNotSatisfied));

    /// <summary>Gets the <c>StringEmpty</c> resource string.</summary>
    internal static string StringEmpty => Required(nameof(StringEmpty));

    /// <summary>Gets the <c>Freezable_CantBeFrozen</c> resource string.</summary>
    internal static string Freezable_CantBeFrozen => Required(nameof(Freezable_CantBeFrozen));

    /// <summary>Gets the <c>TypeMetadataCannotChangeAfterUse</c> resource string.</summary>
    internal static string TypeMetadataCannotChangeAfterUse => Required(nameof(TypeMetadataCannotChangeAfterUse));

    /// <summary>Gets the <c>Enum_Invalid</c> resource string.</summary>
    internal static string Enum_Invalid => Required(nameof(Enum_Invalid));

    /// <summary>Gets the <c>CannotConvertStringToType</c> resource string.</summary>
    internal static string CannotConvertStringToType => Required(nameof(CannotConvertStringToType));

    /// <summary>Gets the resource string with the given name in the current UI culture, or null when the name is empty or unknown, as WPF does.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns>The resource string, or null when no resource has that name.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
    internal static string? Get(string? name)
    {
        return _resourceManager.GetString(name ?? throw new ArgumentNullException(nameof(name)), CultureInfo.CurrentUICulture);
    }

    /// <summary>Gets the resource string with the given name and formats it with the given arguments.</summary>
    /// <param name="name">The resource name.</param>
    /// <param name="args">The values to insert into the composite format string, or null to return the format unchanged.</param>
    /// <returns>The formatted resource string, or null when no resource has that name and <paramref name="args"/> is null.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null, or the resource is unknown and <paramref name="args"/> is not null.</exception>
    internal static string? Get(string? name, params object?[]? args) => Format(Get(name), args);

    /// <summary>Formats a resource string with the current culture.</summary>
    /// <param name="format">The composite format string.</param>
    /// <param name="args">The values to insert into the composite format string, or null to return the format unchanged.</param>
    /// <returns>The formatted string, or null when <paramref name="format"/> and <paramref name="args"/> are both null.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="format"/> is null and <paramref name="args"/> is not null.</exception>
    internal static string? Format(string? format, params object?[]? args)
    {
        return args is null ? format : string.Format(CultureInfo.CurrentCulture, format ?? throw new ArgumentNullException(nameof(format)), args);
    }

    /// <summary>Gets the resource string with the given name, which must exist.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns>The resource string.</returns>
    /// <exception cref="MissingManifestResourceException">The resource does not exist.</exception>
    private static string Required(string name) =>
        Get(name) ?? throw new MissingManifestResourceException($"Resource '{name}' was not found.");
}
