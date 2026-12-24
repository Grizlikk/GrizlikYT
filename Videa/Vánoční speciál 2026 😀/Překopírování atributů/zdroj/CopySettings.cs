using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CopyAttributes
{
    internal class CopyAttributesSettings : INotifyPropertyChanged
    {
        private bool copyCreationTime;
        public bool CopyCreationTime
        {
            get { return copyCreationTime; }
            set
            {
                if (copyCreationTime != value)
                {
                    copyCreationTime = value;
                    NotifyPropertyChanged(nameof(CopyCreationTime));
                }

            }
        }

        private bool copyLastWriteTime;
        public bool CopyLastWriteTime
        {
            get { return copyLastWriteTime; }
            set
            {
                if (copyLastWriteTime != value)
                {
                    copyLastWriteTime = value;
                    NotifyPropertyChanged(nameof(CopyLastWriteTime));
                }
            }
        }

        private bool copyLastAccessTime;
        public bool CopyLastAccessTime
        {
            get { return copyLastAccessTime; }
            set
            {
                if (copyLastAccessTime != value)
                {
                    copyLastAccessTime = value;
                    NotifyPropertyChanged(nameof(CopyLastAccessTime));
                }
            }
        }

        private bool copyReadOnlyAttribute;
        public bool CopyReadOnlyAttribute
        {
            get { return copyReadOnlyAttribute; }
            set
            {
                if (copyReadOnlyAttribute != value)
                {
                    copyReadOnlyAttribute = value;
                    NotifyPropertyChanged(nameof(CopyReadOnlyAttribute));
                }
            }
        }

        private bool copyHiddenAttribute;
        public bool CopyHiddenAttribute
        {
            get { return copyHiddenAttribute; }
            set
            {
                if (copyHiddenAttribute != value)
                {
                    copyHiddenAttribute = value;
                    NotifyPropertyChanged(nameof(CopyHiddenAttribute));
                }
            }
        }

        private bool copySystemAttribute;
        public bool CopySystemAttribute
        {
            get { return copySystemAttribute; }
            set
            {
                if (copySystemAttribute != value)
                {
                    copySystemAttribute = value;
                    NotifyPropertyChanged(nameof(CopySystemAttribute));
                }
            }
        }

        public CopyAttributesSettings Clone() { return (CopyAttributesSettings)MemberwiseClone(); }

        public event PropertyChangedEventHandler? PropertyChanged;
        public void NotifyPropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }

    internal class CopyFoldersPathsSettings : INotifyPropertyChanged
    {
        private string sourcePath = string.Empty;
        public string SourcePath
        {
            get { return sourcePath; }
            set
            {
                if (sourcePath != value)
                {
                    sourcePath = value;
                    NotifyPropertyChanged(nameof(SourcePath));
                    if (sourcePathChangeCallback != null) sourcePathChangeCallback();
                }
            }
        }

        private string targetPath = string.Empty;
        public string TargetPath
        {
            get { return targetPath; }
            set
            {
                if (targetPath != value)
                {
                    targetPath = value;
                    NotifyPropertyChanged(nameof(TargetPath));
                    if (targetPathChangeCallback != null) targetPathChangeCallback();
                }
            }
        }

        private bool includeSubfolders;
        public bool IncludeSubfolders
        {
            get { return includeSubfolders; }
            set
            {
                if (includeSubfolders != value)
                {
                    includeSubfolders = value;
                    NotifyPropertyChanged(nameof(IncludeSubfolders));
                    if (includeSubfoldersChangeCallback != null) includeSubfoldersChangeCallback();
                }
            }
        }

        private Action? includeSubfoldersChangeCallback;
        private Action? sourcePathChangeCallback;
        private Action? targetPathChangeCallback;

        public CopyFoldersPathsSettings(Action? includeSubfoldersChangeCallback = null, Action? sourcePathChangeCallback = null, Action? targetPathChangeCallback = null)
        {
            this.includeSubfoldersChangeCallback = includeSubfoldersChangeCallback;
            this.sourcePathChangeCallback = sourcePathChangeCallback;
            this.targetPathChangeCallback = targetPathChangeCallback;
        }


        public event PropertyChangedEventHandler? PropertyChanged;
        public void NotifyPropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }

    internal class CopyFilesPathsSetting : INotifyPropertyChanged
    {
        private int LimitRange(int value, int maxInclusive, int minInclusive = 0)
        {
            if (value < minInclusive) return minInclusive;
            if (value > maxInclusive) return maxInclusive;
            return value;
        }

        public List<string> SourceFiles { get; private set; } = new List<string>();
        private int sourceFilesIndex = 0;
        public int SourceFilesIndex
        {
            get { return sourceFilesIndex; }
            set
            {
                if (sourceFilesIndex != value)
                {
                    sourceFilesIndex = LimitRange(value, SourceFiles.Count - 1);

                    DisplayedSourceFile = SourceFiles[sourceFilesIndex];
                }
            }
        }

        private string displayedSourceFile = string.Empty;
        public string DisplayedSourceFile
        {
            get { return displayedSourceFile; }
            set
            {
                if (displayedSourceFile != value)
                {
                    displayedSourceFile = value;
                    SourceFiles[SourceFilesIndex] = displayedSourceFile;
                    NotifyPropertyChanged(nameof(DisplayedSourceFile));
                }
            }
        }
        public void AddSourceFile(string sourceFile)
        {
            if (SourceFiles[0] == string.Empty)
            {
                SourceFiles[0] = sourceFile;
                DisplayedSourceFile = sourceFile;
            }
            else
            {
                SourceFiles.Add(sourceFile);
            }

            if (filesDataChangedCallback != null) filesDataChangedCallback();
        }
        public void RemoveSourceFile(int index)
        {
            if (SourceFiles.Count == 1)
            {
                SourceFiles[0] = string.Empty;
                DisplayedSourceFile = string.Empty;
            }
            else
            {
                SourceFiles.RemoveAt(index);
                SourceFilesIndex--;
            }

            if (filesDataChangedCallback != null) filesDataChangedCallback();
        }


        public List<string> DestinationFiles { get; private set; } = new List<string>();
        private int destinationFilesIndex = 0;
        public int DestinationFilesIndex
        {
            get { return destinationFilesIndex; }
            set
            {
                if (destinationFilesIndex != value)
                {
                    destinationFilesIndex = LimitRange(value, DestinationFiles.Count - 1);

                    DisplayedDestinationFile = DestinationFiles[destinationFilesIndex];
                }
            }
        }
        private string displayedDestinationFile = string.Empty;
        public string DisplayedDestinationFile
        {
            get { return displayedDestinationFile; }
            set
            {
                if (displayedDestinationFile != value)
                {
                    displayedDestinationFile = value;
                    DestinationFiles[DestinationFilesIndex] = displayedDestinationFile;
                    NotifyPropertyChanged(nameof(DisplayedDestinationFile));
                }
            }
        }
        public void AddDestinationFile(string targetFile)
        {
            if (DestinationFiles[0] == string.Empty)
            {
                DestinationFiles[0] = targetFile;
                DisplayedDestinationFile = targetFile;
            }
            else
            {
                DestinationFiles.Add(targetFile);
            }

            if (filesDataChangedCallback != null) filesDataChangedCallback();
        }
        public void RemoveDestinationFile(int index)
        {
            if (DestinationFiles.Count == 1)
            {
                DestinationFiles[0] = string.Empty;
                DisplayedDestinationFile = string.Empty;
            }
            else
            {
                DestinationFiles.RemoveAt(index);
                DestinationFilesIndex--;
            }

            if (filesDataChangedCallback != null) filesDataChangedCallback();
        }

        private Action? filesDataChangedCallback;

        public CopyFilesPathsSetting(Action? filesDataChangedCallback = null)
        {
            SourceFiles.Add(string.Empty);
            DestinationFiles.Add(string.Empty);

            this.filesDataChangedCallback = filesDataChangedCallback;
        }


        public event PropertyChangedEventHandler? PropertyChanged;
        public void NotifyPropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
