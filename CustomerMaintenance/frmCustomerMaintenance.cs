using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CustomerMaintenance.Models.DataLayer;

namespace CustomerMaintenance;

public partial class frmCustomerMaintenance : Form
{
    public frmCustomerMaintenance()
    {
        InitializeComponent();
    }

    private MMABooksDataAccess data = new();
    private Customer? selectedCustomer = null;

    // private constants for the index values of the Modify and Delete button columns
    private const int ModifyIndex = 6;
    private const int DeleteIndex = 7;

    // paging constants and variables
    private const int MaxRowsPerPage = 10;   // maximum number of rows per page
    private int totalRows = 0;               // total number of rows
    private int totalPages = 1;              // total number of pages
    private int currentPage = 1;             // current page number
    private List<CustomerDTO> customers = new();

    private void frmCustomerDisplay_Load(object sender, EventArgs e)
    {
        // retrieve total rows from data access and compute paging, then display first page
        try
        {
            totalRows = data.TotalCustomers;
        }
        catch (DataAccessException ex)
        {
            HandleDataAccessError(ex);
            return;
        }

        totalPages = Math.Max(1, (int)Math.Ceiling(totalRows / (double)MaxRowsPerPage));
        currentPage = 1;

        RefreshCustomers();
        DisplayCustomers();
    }

    private void RefreshCustomers()
    {
        try
        {
            // update totalRows from database (in case of add/delete)
            totalRows = data.TotalCustomers;
            totalPages = Math.Max(1, (int)Math.Ceiling(totalRows / (double)MaxRowsPerPage));

            if (currentPage > totalPages) currentPage = totalPages;
        }
        catch (DataAccessException ex)
        {
            HandleDataAccessError(ex);
            customers = new List<CustomerDTO>();
        }
    }

    private void DisplayCustomers()
    {
        // calculate paging values and request the page from the data layer
        int skip = (currentPage - 1) * MaxRowsPerPage;
        int take = MaxRowsPerPage;

        try
        {
            customers = data.GetCustomers(skip, take);
        }
        catch (DataAccessException ex)
        {
            HandleDataAccessError(ex);
            customers = new List<CustomerDTO>();
        }

        // reload current page (customers contains only the page rows)
        dgvCustomers.Columns.Clear();

        dgvCustomers.DataSource = customers;

        // format grid
        dgvCustomers.EnableHeadersVisualStyles = false;
        dgvCustomers.ColumnHeadersDefaultCellStyle.Font =
            new Font("Arial", 9, FontStyle.Bold);
        dgvCustomers.ColumnHeadersDefaultCellStyle.BackColor = Color.Goldenrod;
        dgvCustomers.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;

        // format the odd numbered rows
        dgvCustomers.AlternatingRowsDefaultCellStyle.BackColor = Color.Beige;

        // format the columns (only if there are columns)
        if (dgvCustomers.Columns.Count >= 6)
        {
            dgvCustomers.Columns[0].Visible = false;  // hide customerID column
            dgvCustomers.Columns[1].Width = 150;
            dgvCustomers.Columns[2].Width = 180;
            dgvCustomers.Columns[3].Width = 110;
            dgvCustomers.Columns[4].Width = 60;
            dgvCustomers.Columns[5].Width = 90;
            dgvCustomers.Columns[5].HeaderText = "Zip Code";
        }

        // add column for modify button
        DataGridViewButtonColumn modifyColumn = new()
        {
            UseColumnTextForButtonValue = true,
            HeaderText = "",
            Text = "Modify"
        };
        dgvCustomers.Columns.Insert(ModifyIndex, modifyColumn);

        // add column for delete button
        DataGridViewButtonColumn deleteColumn = new()
        {
            UseColumnTextForButtonValue = true,
            HeaderText = "",
            Text = "Delete"
        };
        dgvCustomers.Columns.Insert(DeleteIndex, deleteColumn);

        EnableDisableButtons();
    }

    private void EnableDisableButtons()
    {
        bool hasRows = totalRows > 0;
        btnFirst.Enabled = hasRows && currentPage > 1;
        btnPrevious.Enabled = hasRows && currentPage > 1;
        btnNext.Enabled = hasRows && currentPage < totalPages;
        btnLast.Enabled = hasRows && currentPage < totalPages;
    }

    private void dgvCustomers_CellClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex > -1)
        {
            if (e.ColumnIndex == ModifyIndex || e.ColumnIndex == DeleteIndex)
            {
                int customerID = Convert.ToInt32(dgvCustomers.Rows[e.RowIndex].Cells[0].Value);
                selectedCustomer = data.FindCustomer(customerID);
            }

            if (selectedCustomer != null)
            {
                if (e.ColumnIndex == ModifyIndex)
                {
                    ModifyCustomer();
                }
                else if (e.ColumnIndex == DeleteIndex)
                {
                    DeleteCustomer();
                }
            }
        }
    }

    private void ModifyCustomer()
    {
        frmAddModifyCustomer addModifyCustomerForm = new()
        {
            Customer = selectedCustomer!,
            States = data.GetStates()
        };

        DialogResult result = addModifyCustomerForm.ShowDialog();
        if (result == DialogResult.OK)
        {
            try
            {
                selectedCustomer = addModifyCustomerForm.Customer;
                data.UpdateCustomer(selectedCustomer);
                RefreshCustomers();
                DisplayCustomers();
            }
            catch (DataAccessException ex)
            {
                HandleDataAccessError(ex);
            }
        }
    }

    private void DeleteCustomer()
    {
        DialogResult result =
            MessageBox.Show($"Delete {selectedCustomer!.Name}",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (result == DialogResult.Yes)
        {
            try
            {
                data.RemoveCustomer(selectedCustomer!);
                RefreshCustomers();
                DisplayCustomers();
            }
            catch (DataAccessException ex)
            {
                HandleDataAccessError(ex);
            }
        }
    }

    private void btnAdd_Click(object sender, EventArgs e)
    {
        frmAddModifyCustomer addModifyCustomerForm = new()
        {
            States = data.GetStates()
        };
        DialogResult result = addModifyCustomerForm.ShowDialog();
        if (result == DialogResult.OK)
        {
            try
            {
                selectedCustomer = addModifyCustomerForm.Customer;
                data.AddCustomer(selectedCustomer);
                RefreshCustomers();
                DisplayCustomers();
            }
            catch (DataAccessException ex)
            {
                HandleDataAccessError(ex);
            }
        }
    }

    private void HandleDataAccessError(DataAccessException ex)
    {
        // if concurrency conflict, re-display products
        if (ex.IsConcurrencyError)
        {
            RefreshCustomers();
            DisplayCustomers();
        }

        // display error message in dialog with error type as title
        MessageBox.Show(ex.Message, ex.ErrorType);
    }

    private void btnExit_Click(object sender, EventArgs e)
    {
        this.Close();
    }

    // Paging button handlers
    private void btnFirst_Click(object sender, EventArgs e)
    {
        // set to first page and display
        currentPage = 1;
        DisplayCustomers();
    }

    private void btnPrevious_Click(object sender, EventArgs e)
    {
        if (currentPage > 1)
        {
            currentPage--;
            RefreshCustomers();
            DisplayCustomers();
        }
    }

    private void btnNext_Click(object sender, EventArgs e)
    {
        if (currentPage < totalPages)
        {
            currentPage++;
            RefreshCustomers();
            DisplayCustomers();
        }
    }

    private void btnLast_Click(object sender, EventArgs e)
    {
        if (currentPage != totalPages)
        {
            currentPage = totalPages;
            RefreshCustomers();
            DisplayCustomers();
        }
    }
}
