namespace LibAuth.Cdut.Edu.Cn.Infrastructure.CdutCas;

#nullable disable
     
    // 注意: 生成的代码可能至少需要 .NET Framework 4.5 或 .NET Core/Standard 2.0。
    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://www.yale.edu/tp/cas")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://www.yale.edu/tp/cas", IsNullable = false)]
    public partial class serviceResponse
    {

        private serviceResponseAuthenticationSuccess authenticationSuccessField;

        /// <remarks/>
        public serviceResponseAuthenticationSuccess authenticationSuccess
        {
            get
            {
                return this.authenticationSuccessField;
            }
            set
            {
                this.authenticationSuccessField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://www.yale.edu/tp/cas")]
    public partial class serviceResponseAuthenticationSuccess
    {

        private ulong userField;

        private serviceResponseAuthenticationSuccessAttributes attributesField;

        /// <remarks/>
        public ulong user
        {
            get
            {
                return this.userField;
            }
            set
            {
                this.userField = value;
            }
        }

        /// <remarks/>
        public serviceResponseAuthenticationSuccessAttributes attributes
        {
            get
            {
                return this.attributesField;
            }
            set
            {
                this.attributesField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://www.yale.edu/tp/cas")]
    public partial class serviceResponseAuthenticationSuccessAttributes
    {

        private string deptNameField;

        private object idCardField;

        private string typeNameField;

        private string identityTypeNameField;

        private object remarkField;

        private object dnField;

        private string typeField;

        private ushort organizationIdField;

        private object nickField;

        private object telField;

        private string idField;

        private object emailField;

        private string identityTypeCodeField;

        private ushort dicOrgIdField;

        private ulong staffNoField;

        private string organizationNameField;

        private object mobileField;

        private string userNameField;

        private string userIdField;

        private string typeCodeField;

        private string accountIdField;

        private ulong ssoAccountField;

        private ushort organizationCodeField;

        private string nameField;

        private ulong localAccountField;

        private ulong studentNoField;

        private string identityTypeIdField;

        private ushort deptCodeField;

        /// <remarks/>
        public string deptName
        {
            get
            {
                return this.deptNameField;
            }
            set
            {
                this.deptNameField = value;
            }
        }

        /// <remarks/>
        public object idCard
        {
            get
            {
                return this.idCardField;
            }
            set
            {
                this.idCardField = value;
            }
        }

        /// <remarks/>
        public string typeName
        {
            get
            {
                return this.typeNameField;
            }
            set
            {
                this.typeNameField = value;
            }
        }

        /// <remarks/>
        public string identityTypeName
        {
            get
            {
                return this.identityTypeNameField;
            }
            set
            {
                this.identityTypeNameField = value;
            }
        }

        /// <remarks/>
        public object remark
        {
            get
            {
                return this.remarkField;
            }
            set
            {
                this.remarkField = value;
            }
        }

        /// <remarks/>
        public object dn
        {
            get
            {
                return this.dnField;
            }
            set
            {
                this.dnField = value;
            }
        }

        /// <remarks/>
        public string type
        {
            get
            {
                return this.typeField;
            }
            set
            {
                this.typeField = value;
            }
        }

        /// <remarks/>
        public ushort organizationId
        {
            get
            {
                return this.organizationIdField;
            }
            set
            {
                this.organizationIdField = value;
            }
        }

        /// <remarks/>
        public object nick
        {
            get
            {
                return this.nickField;
            }
            set
            {
                this.nickField = value;
            }
        }

        /// <remarks/>
        public object tel
        {
            get
            {
                return this.telField;
            }
            set
            {
                this.telField = value;
            }
        }

        /// <remarks/>
        public string id
        {
            get
            {
                return this.idField;
            }
            set
            {
                this.idField = value;
            }
        }

        /// <remarks/>
        public object email
        {
            get
            {
                return this.emailField;
            }
            set
            {
                this.emailField = value;
            }
        }

        /// <remarks/>
        public string identityTypeCode
        {
            get
            {
                return this.identityTypeCodeField;
            }
            set
            {
                this.identityTypeCodeField = value;
            }
        }

        /// <remarks/>
        public ushort dicOrgId
        {
            get
            {
                return this.dicOrgIdField;
            }
            set
            {
                this.dicOrgIdField = value;
            }
        }

        /// <remarks/>
        public ulong staffNo
        {
            get
            {
                return this.staffNoField;
            }
            set
            {
                this.staffNoField = value;
            }
        }

        /// <remarks/>
        public string organizationName
        {
            get
            {
                return this.organizationNameField;
            }
            set
            {
                this.organizationNameField = value;
            }
        }

        /// <remarks/>
        public object mobile
        {
            get
            {
                return this.mobileField;
            }
            set
            {
                this.mobileField = value;
            }
        }

        /// <remarks/>
        public string userName
        {
            get
            {
                return this.userNameField;
            }
            set
            {
                this.userNameField = value;
            }
        }

        /// <remarks/>
        public string userId
        {
            get
            {
                return this.userIdField;
            }
            set
            {
                this.userIdField = value;
            }
        }

        /// <remarks/>
        public string typeCode
        {
            get
            {
                return this.typeCodeField;
            }
            set
            {
                this.typeCodeField = value;
            }
        }

        /// <remarks/>
        public string accountId
        {
            get
            {
                return this.accountIdField;
            }
            set
            {
                this.accountIdField = value;
            }
        }

        /// <remarks/>
        public ulong ssoAccount
        {
            get
            {
                return this.ssoAccountField;
            }
            set
            {
                this.ssoAccountField = value;
            }
        }

        /// <remarks/>
        public ushort organizationCode
        {
            get
            {
                return this.organizationCodeField;
            }
            set
            {
                this.organizationCodeField = value;
            }
        }

        /// <remarks/>
        public string name
        {
            get
            {
                return this.nameField;
            }
            set
            {
                this.nameField = value;
            }
        }

        /// <remarks/>
        public ulong localAccount
        {
            get
            {
                return this.localAccountField;
            }
            set
            {
                this.localAccountField = value;
            }
        }

        /// <remarks/>
        public ulong studentNo
        {
            get
            {
                return this.studentNoField;
            }
            set
            {
                this.studentNoField = value;
            }
        }

        /// <remarks/>
        public string identityTypeId
        {
            get
            {
                return this.identityTypeIdField;
            }
            set
            {
                this.identityTypeIdField = value;
            }
        }

        /// <remarks/>
        public ushort deptCode
        {
            get
            {
                return this.deptCodeField;
            }
            set
            {
                this.deptCodeField = value;
            }
        }
    }

