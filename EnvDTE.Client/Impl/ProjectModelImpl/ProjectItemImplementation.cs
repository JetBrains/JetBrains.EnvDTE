using System;
using EnvDTE;
using JetBrains.Annotations;
using JetBrains.EnvDTE.Client.Impl.AstImpl;
using JetBrains.EnvDTE.Client.Impl.ProjectModelImpl.PropertyImpl;
using JetBrains.EnvDTE.Client.Util;
using JetBrains.Rider.Model;

namespace JetBrains.EnvDTE.Client.Impl.ProjectModelImpl
{
    public class ProjectItemImplementation(
        [NotNull] DteImplementation dte,
        [NotNull] ProjectItemModel projectItemModel,
        [NotNull] ProjectImplementation containingProject)
        : ProjectItem
    {
        private const string FullPathProperty = "FullPath";

        [CanBeNull] private ProjectItemPropertiesImplementation _properties;
        protected DteImplementation DteImplementation => dte;
        internal ProjectItemModel ProjectItemModel => projectItemModel;

        [NotNull] public DTE DTE => dte;

        public short FileCount => 1;

        [NotNull]
        public string Name
        {
            get => dte.DteProtocolModel.ProjectItem_get_Name.Sync(new(projectItemModel));
            set => dte
                .DteProtocolModel
                .ProjectItem_set_Name
                .Sync(new ProjectItem_set_NameRequest(value, projectItemModel));
        }

        [NotNull] public virtual string Kind =>
            dte.DteProtocolModel.ProjectItem_get_Kind.Sync(new(projectItemModel)).FromRdItemKindModel();

        [CanBeNull]
        public FileCodeModel FileCodeModel
        {
            get
            {
                if (Kind != Constants.vsProjectItemKindPhysicalFile) return null;
                var language = dte.DteProtocolModel.ProjectItem_get_Language.Sync(new(projectItemModel));
                return !language.IsSupportedLanguage() ? null : new FileCodeModelImpl(dte, this);
            }
        }

        [NotNull]
        public virtual ProjectItems ProjectItems =>
            new ProjectItemsImplementation(dte, containingProject, this, projectItemModel);

        public ProjectItems Collection => containingProject.ProjectItems;

        public virtual object Object => this;
        public virtual Project SubProject => null;
        public Project ContainingProject => containingProject;

        public Properties Properties
        {
            get
            {
                _properties ??= new ProjectItemPropertiesImplementation(dte, this, projectItemModel,
                    dte.DteProtocolModel.ProjectItem_get_Kind.Sync(new(projectItemModel)));
                return _properties;
            }
        }

        public void Remove() => dte.DteProtocolModel.ProjectItem_remove.Sync(new(projectItemModel));

        [CanBeNull]
        public string get_FileNames(short index)
        {
            // The index is documented as 1-based, but VS also accepts 0 and existing consumers (e.g. T4 templates) rely on it
            if (index < 0 || index > FileCount) throw new ArgumentOutOfRangeException(nameof(index));
            return FullPath;
        }

        public bool get_IsOpen(string viewKind = Constants.vsViewKindAny) =>
            IsPhysicalFile && dte.ItemOperations.IsFileOpen(FullPath, viewKind);

        public Window Open(string viewKind = Constants.vsViewKindPrimary) => IsPhysicalFile
            ? dte.ItemOperations.OpenFile(FullPath, viewKind)
            : throw new InvalidOperationException("Only file project items can be opened.");

        [CanBeNull]
        private string FullPath =>
            dte.DteProtocolModel.ProjectItem_get_Property.Sync(new(FullPathProperty, projectItemModel));

        // `Kind` is overridden for solution items, so the kind of the underlying item has to be requested
        private bool IsPhysicalFile =>
            dte.DteProtocolModel.ProjectItem_get_Kind.Sync(new(projectItemModel)) == ProjectItemKindModel.PhysicalFile;

        #region NotImplemented

        public bool IsDirty
        {
            get => throw new NotImplementedException();
            set => throw new NotImplementedException();
        }

        public object ExtenderNames => throw new NotImplementedException();
        public string ExtenderCATID => throw new NotImplementedException();

        public bool Saved
        {
            get => throw new NotImplementedException();
            set => throw new NotImplementedException();
        }

        public ConfigurationManager ConfigurationManager => throw new NotImplementedException();
        public Document Document => throw new NotImplementedException();
        public bool SaveAs(string newFileName) => throw new NotImplementedException();
        public void ExpandView() => throw new NotImplementedException();
        public object get_Extender(string extenderName) => throw new NotImplementedException();
        public void Save(string fileName = "") => throw new NotImplementedException();
        public void Delete() => throw new NotImplementedException();

        #endregion NotImplemented

        public override bool Equals(object obj) =>
            ReferenceEquals(this, obj) || obj is ProjectItemImplementation other &&
            projectItemModel.Equals(other.ProjectItemModel);

        public override int GetHashCode() => ProjectItemModel.GetHashCode();
    }
}
