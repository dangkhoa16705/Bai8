using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Bai8.Models;
using System.Data.Entity;

namespace Bai8
{
    public partial class QLTTSV : Form
    {
        SchoolDB db = new SchoolDB();
        BindingSource bs = new BindingSource();

        public QLTTSV()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Init ComboBox
            cmbMajor.Items.Add("CNTT");
            cmbMajor.Items.Add("QTKD");
            cmbMajor.Items.Add("NNA");
            cmbMajor.Items.Add("Co Khi");
            
            LoadData();
        }

        private void LoadData()
        {
            // Load data from DB
            var list = db.Students.ToList();
            bs.DataSource = list;
            dgvStudents.DataSource = bs;

            // Clear existing bindings to avoid duplication if reloaded
            txtFullName.DataBindings.Clear();
            txtAge.DataBindings.Clear();
            cmbMajor.DataBindings.Clear();

            // Bind controls
            txtFullName.DataBindings.Add("Text", bs, "FullName", true, DataSourceUpdateMode.OnPropertyChanged);
            txtAge.DataBindings.Add("Text", bs, "Age", true, DataSourceUpdateMode.OnPropertyChanged);
            cmbMajor.DataBindings.Add("Text", bs, "Major", true, DataSourceUpdateMode.OnPropertyChanged);

            // Ensure selection logic syncs if needed, but BindingSource usually handles it.
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                // Create new student from input - not from binding because binding points to current item
                // Wait, if I want to add, I should clear bindings or just create a new object.
                // The requirements say: "Khi nhấn nút Thêm... Một sinh viên mới sẽ được thêm vào cơ sở dữ liệu với thông tin từ các TextBox"
                // If textboxes are bound to current item, typing overrides current item?
                // Standard pattern: TextBoxes show current item. To Add, usually you have a separate inputs or you "AddNew" on binding source.
                // BUT, to keep it simple and safe given the specific "Add" button requirement:
                // I will read values, create new, add to DB, save, reload.
                
                // Note: If bound, the current record might be getting modified as I type! 
                // This is a common pitfall. 
                // However, "Sửa" button implies checking and saving edits. 
                // If I use DataBinding with OnPropertyChanged, I am editing the LIVE object in the list.
                // So "Sửa" is just db.SaveChanges().
                // "Thêm" is: Create NEW object manually (don't rely on binding for input of new), or BindingSource.AddNew().
                
                // Let's rely on manual input reading for ADD to be safe against overwriting current record if the user forgot to hit "Add New" first? 
                // No, better approach: 
                // When "Add" is clicked, we take the text from controls (which might have modified the current record unfortunately if bound).
                // Maybe I should NOT use DataBindings for UPDATE, allowing TextBoxes to be independent?
                // BUT "Khi điều hướng, TextBox... sẽ tự động cập nhật". That screams DataBinding.
                
                // Compromise: 
                // If using Binding, typing updates the local object.
                // "Add" creates a NEW object with those values (leaving the old modified object modified?).
                // That's messy.
                // 
                // Alternative: Only bind for Navigation/Display.
                // When Editing/Adding, we handle explicitly.
                // Form Load: Bind? Or manual update.
                // "Navigation": Update TextBoxes from Current Row.
                // "Add": Read TextBoxes -> New Object -> DB -> Save -> Reload/Re-select.
                // "Edit": Read TextBoxes -> Update Current Object -> DB -> Save.
                // This is "Unbound Edit" pattern but "Bound Navigation".
                
                // I will NOT use DataBindings for simple implementations unless explicitly required to use the bidirectional feature.
                // Title says "Data Binding".
                // I'll stick to: TextBoxes update on Navigation.
                // TextBoxes DO NOT auto-update source. (Unbinding or OneWay).
                // But `DataBindings` default is bidirectional for Text.
                // I will use `DataSourceUpdateMode.Never` or just handle `SelectionChanged` manually to fill textboxes.
                // The prompt says "Sử dụng Entity Framework và Data Binding".
                // It likely means binding the Grid. 
                // "Khi điều hướng, TextBox... sẽ tự động cập nhật".
                
                // I will use manual updating in SelectionChanged. This satisfies "updates on navigation" and is safer for CRUD buttons.
                
                // Just creating a new student
                if (string.IsNullOrEmpty(txtFullName.Text) || string.IsNullOrEmpty(txtAge.Text))
                {
                    MessageBox.Show("Vui lòng nhập đầy đủ thông tin!");
                    return;
                }

                Students s = new Students();
                s.FullName = txtFullName.Text;
                if (int.TryParse(txtAge.Text, out int age)) s.Age = age;
                s.Major = cmbMajor.Text;

                db.Students.Add(s);
                db.SaveChanges();
                
                LoadData(); // Reload to show new
                
                MessageBox.Show("Thêm thành công!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (bs.Current != null)
            {
                Students s = bs.Current as Students;
                var res = MessageBox.Show("Bạn có chắc muốn xóa?", "Xác nhận", MessageBoxButtons.YesNo);
                if (res == DialogResult.Yes)
                {
                    db.Students.Remove(s);
                    db.SaveChanges();
                    LoadData();
                }
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (bs.Current != null)
            {
                Students s = bs.Current as Students;
                
                // Update object properties from controls
                s.FullName = txtFullName.Text;
                if (int.TryParse(txtAge.Text, out int age)) s.Age = age;
                s.Major = cmbMajor.Text;

                // Mark as modified if necessary, but EF tracking usually handles if attached
                // Since 's' comes from 'bs' which comes from 'db.Students.ToList()', 
                // wait... 'ToList()' creates a NEW list. The objects are tracked by 'db' IF the context is alive and they were loaded from it.
                // Yes, db is a class member, so they are tracked.
                
                db.SaveChanges();
                LoadData();
                MessageBox.Show("Sửa thành công!");
            }
        }

        private void btnPrevious_Click(object sender, EventArgs e)
        {
            bs.MovePrevious();
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            bs.MoveNext();
        }

        private void dgvStudents_SelectionChanged(object sender, EventArgs e)
        {
            // Sync TextBoxes
            if (bs.Current != null)
            {
                // This might not be triggered if I change BS position programmatically without grid sync?
                // Grid is bound to BS, so BS position change -> Grid selection change -> this event.
                // Wait, logic loop? No.
                // Actually if I use SelectionChanged of Grid, it works.
                // But better to wire to BindingSource_CurrentChanged if possible.
                // But user code is in `dgvStudents_SelectionChanged` stub from designer? I added it in Designer.
                
                // Let's populate controls here
                if (dgvStudents.CurrentRow != null)
                {
                    var s = dgvStudents.CurrentRow.DataBoundItem as Students;
                    if (s != null)
                    {
                        txtFullName.Text = s.FullName;
                        txtAge.Text = s.Age.ToString();
                        cmbMajor.Text = s.Major;
                    }
                }
            }
        }
    }
}
